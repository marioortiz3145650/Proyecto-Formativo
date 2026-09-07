import sys
import os
import time
import json
import base64
import threading
import cv2
import numpy as np
from datetime import datetime
from flask import Flask, Response, jsonify, request

# Asegurar path
BASE_DIR = os.path.dirname(os.path.abspath(__file__))
if BASE_DIR not in sys.path:
    sys.path.append(BASE_DIR)

from config.system_config import SystemConfig
from calibration.calibration_manager import CalibrationManager
from camera.camera_manager import CameraManager
from vision.egg_detector import EggDetector
from vision.egg_measurement import EggMeasurement
from vision.volume_calculator import VolumeCalculator
from scale.display_detector import DisplayDetector
from scale.digit_recognizer import DigitRecognizer
from scale.weight_reader import WeightReader
from scale.weight_filter import WeightFilter

import logging
log = logging.getLogger('werkzeug')
log.setLevel(logging.ERROR)

app = Flask(__name__)

start_time = time.time()
def log_benchmark(msg):
    elapsed = time.time() - start_time
    print(f"[{elapsed:.2f}s] [Python] {msg}")

log_benchmark("Iniciando servicio de cámaras e IA Python")

@app.after_request
def after_request(response):
    response.headers.add('Access-Control-Allow-Origin', '*')
    response.headers.add('Access-Control-Allow-Headers', 'Content-Type,Authorization')
    response.headers.add('Access-Control-Allow-Methods', 'GET,PUT,POST,DELETE,OPTIONS')
    return response

# Inicialización de componentes del sistema
config = SystemConfig()
log_benchmark("Configuración cargada")

calibration_mgr = CalibrationManager(config)
log_benchmark("Calibración cargada (sin ejecuciones automáticas de recalibración)")

camera_mgr = CameraManager(
    camera_index=config.get("camera_index", 0),
    width=config.get("camera_width", 640),
    height=config.get("camera_height", 480)
)
log_benchmark("Gestor de cámara instanciado")

egg_detector = EggDetector(
    brightness=config.get("brightness", 0),
    contrast=config.get("contrast", 1.0),
    min_area=config.get("min_area", 300),
    max_area=config.get("max_area", 100000)
)
egg_measurer = EggMeasurement(calibration_mgr)
volume_calc = VolumeCalculator()
log_benchmark("Detectores y calculadores de volumen instanciados")

display_detector = DisplayDetector(
    roi_x=config.get("roi_x", 240),
    roi_y=config.get("roi_y", 365),
    roi_w=config.get("roi_w", 150),
    roi_h=config.get("roi_h", 75)
)
digit_recognizer = DigitRecognizer(config.get("pytorch_model_path"))
if digit_recognizer.is_model_available:
    log_benchmark("Modelo PyTorch cargado (map_location=cpu)")
else:
    log_benchmark("Modelo PyTorch no disponible (operando en modo alternativo OCR 7-seg)")

weight_reader = WeightReader(display_detector, digit_recognizer)
weight_filter = WeightFilter(
    window_size=config.get("weight_window_size", 7),
    min_confidence=config.get("min_confidence", 0.70),
    stability_frames=config.get("stability_frames", 5)
)
log_benchmark("Lector de báscula y filtro de estabilidad listos")

# Estado global compartido en memoria
frame_lock = threading.Lock()
latest_raw_frame = None
latest_annotated_b64 = ""
diagnostic_mode = False
latest_diagnostic_b64 = ""

calibration_mode = False

current_state = {
    "weight": 0.0,
    "confidence_pct": 0.0,
    "category": "N/A",
    "stability_status": "ESPERANDO HUEVO...",
    "is_stable": False,
    "largo_cm": 0.0,
    "ancho_cm": 0.0,
    "length_mm": 0.0,
    "width_mm": 0.0,
    "volume_cm3": 0.0,
    "vol_ellipsoid": 0.0,
    "vol_revolution": 0.0,
    "vol_density": 0.0,
    "px_per_cm": calibration_mgr.pixels_per_cm,
    "px_per_mm": calibration_mgr.pixels_per_cm / 10.0,
    "model_available": digit_recognizer.is_model_available,
    "calibration_status": calibration_mgr.status,
    "scan_count": 0,
    "last_scanned": None,
    "scanned_eggs": []
}

locked_weight = 0.0
last_valid_weight = 0.0
is_locked = False
missing_egg_counter = 0

def classify_egg_by_weight(weight):
    if weight <= 30.0 or weight > 100.0: return "N/A"
    if weight >= 78.0: return "Jumbo"
    if weight >= 67.0: return "AAA"
    if weight >= 60.0: return "AA"
    if weight >= 53.0: return "A"
    if weight >= 46.0: return "B"
    if weight > 30.0:   return "C"
    return "N/A"

def processing_loop():
    """
    Loop principal de captura y visión por computadora en tiempo real.
    """
    global latest_raw_frame, latest_annotated_b64, current_state

    first_frame_logged = False
    first_egg_logged = False

    # Abrir cámara en hilo secundario para no bloquear la inicialización del servidor Flask
    threading.Thread(target=camera_mgr.open, daemon=True).start()

    while True:
        ret, frame = camera_mgr.read_frame()
        if frame is None:
            time.sleep(0.01)
            continue

        # Voltear la cámara 180 grados (arriba/abajo e izquierda/derecha)
        frame = cv2.flip(frame, -1)

        if not first_frame_logged:
            log_benchmark("Primer frame capturado por la cámara")
            first_frame_logged = True

        with frame_lock:
            latest_raw_frame = frame.copy()

        h_f, w_f = frame.shape[:2]
        # Verificar si cambió la configuración de la cámara
        calibration_mgr.check_calibration_integrity(w_f, h_f, camera_mgr.camera_index)

        # 1. Recorte de la Zona del Huevo
        ez_x = max(0, config.get("egg_zone_x", 160))
        ez_y = max(0, config.get("egg_zone_y", 20))
        ez_w = min(w_f - ez_x, config.get("egg_zone_w", 350))
        ez_h = min(h_f - ez_y, config.get("egg_zone_h", 220))

        if ez_w > 10 and ez_h > 10:
            egg_crop = frame[ez_y:ez_y + ez_h, ez_x:ez_x + ez_w]
            found, cnt, mask, hull, ellipse_or_rect = egg_detector.detect(egg_crop)
            if found and not first_egg_logged:
                log_benchmark("Detector inicializado: primer huevo detectado en imagen")
                first_egg_logged = True
        else:
            found, cnt, mask, hull, ellipse_or_rect = False, None, None, None, None

        # 2. Medición y Volumen si el huevo fue detectado
        largo_cm, ancho_cm, vol_cm3 = 0.0, 0.0, 0.0
        length_mm, width_mm = 0.0, 0.0
        v_ellip, v_narushin = 0.0, 0.0

        if found and cnt is not None:
            meas = egg_measurer.measure(cnt, hull, ellipse_or_rect)
            if meas:
                largo_cm = meas["largo_cm"]
                ancho_cm = meas["ancho_cm"]
                length_mm = meas["length_mm"]
                width_mm = meas["width_mm"]

                parallax_factor = calibration_mgr.config.get("parallax_factor", 1.0)
                v_res = volume_calc.calculate_all(mask, cnt, largo_cm, ancho_cm, calibration_mgr.pixels_per_cm, parallax_factor=parallax_factor)
                vol_cm3 = v_res["volumen_cm3"]
                v_ellip = v_res["volumen_elipsoide_cm3"]
                v_narushin = v_res["volumen_narushin_cm3"]

        # 3. Lectura de Báscula y Filtrado
        scale_roi = display_detector.crop_display(frame)
        img_quality = "N/A"
        if scale_roi is not None and scale_roi.size > 0:
            gray_roi = cv2.cvtColor(scale_roi, cv2.COLOR_BGR2GRAY)
            laplacian_var = cv2.Laplacian(gray_roi, cv2.CV_64F).var()
            mean_brightness = np.mean(gray_roi)
            if laplacian_var < 50 or mean_brightness < 20 or mean_brightness > 230:
                img_quality = "MALA"
            elif laplacian_var < 100 or mean_brightness < 40 or mean_brightness > 200:
                img_quality = "REGULAR"
            else:
                img_quality = "BUENA"

        raw_w, raw_conf, status_msg, proc_details = weight_reader.read_weight(frame)
        if proc_details is not None:
            proc_details["image_quality"] = img_quality
            
        global locked_weight, last_valid_weight, is_locked, missing_egg_counter
        
        has_valid_weight = (10 <= raw_w <= 100)
        
        if has_valid_weight:
            missing_egg_counter = 0
            last_valid_weight = raw_w
            
            if raw_conf >= 58.0 or is_locked:
                if not is_locked or abs(raw_w - locked_weight) > 3.0:
                    locked_weight = raw_w
                    is_locked = True
                    
            final_weight = locked_weight if is_locked else raw_w
            final_conf = raw_conf
            is_stable = is_locked
            stability_text = "ESTABLE" if is_locked else "LECTURA"
            cat = classify_egg_by_weight(final_weight)
        else:
            missing_egg_counter += 1
            if missing_egg_counter <= 15 and (is_locked or last_valid_weight > 30):
                display_w = locked_weight if is_locked else last_valid_weight
                final_weight = display_w
                final_conf = 75.0 if is_locked else 50.0
                is_stable = is_locked
                stability_text = "ESTABLE" if is_locked else "VERIFICANDO..."
                cat = classify_egg_by_weight(display_w)
            else:
                weight_filter.reset()
                locked_weight = 0.0
                last_valid_weight = 0.0
                is_locked = False
                final_weight = 0.0
                final_conf = 0.0
                is_stable = False
                stability_text = "ESPERANDO HUEVO..."
                cat = "N/A"

        # 4. Actualizar Estado Global
        current_state.update({
            "weight": final_weight,
            "confidence_pct": final_conf,
            "category": cat,
            "stability_status": stability_text,
            "is_stable": is_stable,
            "image_quality": img_quality,
            "largo_cm": largo_cm,
            "ancho_cm": ancho_cm,
            "length_mm": length_mm,
            "width_mm": width_mm,
            "volume_cm3": vol_cm3,
            "vol_ellipsoid": v_ellip,
            "vol_revolution": v_narushin,
            "vol_density": round(final_weight / 1.035, 1) if final_weight > 0 else v_narushin,
            "px_per_cm": calibration_mgr.pixels_per_cm,
            "px_per_mm": calibration_mgr.pixels_per_cm / 10.0,
            "calibration_status": calibration_mgr.status,
            "model_available": getattr(weight_reader, "is_available", False) or digit_recognizer.is_model_available
        })

        # 5. Generar Visualización con Overlay
        display = frame.copy()

        # Dibujar recuadro de la zona del huevo
        cv2.rectangle(display, (ez_x, ez_y), (ez_x + ez_w, ez_y + ez_h), (255, 0, 0), 2)
        cv2.putText(display, "Zona Huevo", (ez_x, ez_y - 6), cv2.FONT_HERSHEY_SIMPLEX, 0.5, (255, 0, 0), 1)

        # Dibujar recuadro ROI de la pantalla LCD
        rx, ry, rw, rh = display_detector.roi_x, display_detector.roi_y, display_detector.roi_w, display_detector.roi_h
        cv2.rectangle(display, (rx, ry), (rx + rw, ry + rh), (0, 255, 0), 2)
        cv2.putText(display, "LCD OCR", (rx, ry - 6), cv2.FONT_HERSHEY_SIMPLEX, 0.5, (0, 255, 0), 1)

        # Dibujar slots de dígitos de la báscula
        if proc_details and "slot_predictions" in proc_details:
            for sp in proc_details["slot_predictions"]:
                sx, sy, sw, sh = sp["box"]
                cv2.rectangle(display, (rx + sx, ry + sy), (rx + sx + sw, ry + sy + sh), (0, 255, 120), 1)
                lbl = sp["label"]
                if lbl != "blank":
                    cv2.putText(display, lbl, (rx + sx + 4, ry + sy + 18), cv2.FONT_HERSHEY_SIMPLEX, 0.45, (0, 255, 255), 1)

        # Mostrar ÚNICAMENTE "BASCULA: Xg" (Verde si está bloqueado, blanco si no)
        txt_weight = f"BASCULA: {int(final_weight)}g" if final_weight >= 10 else "BASCULA: 0g"
        txt_color = (0, 255, 0) if is_locked else (255, 255, 255)
        cv2.putText(display, txt_weight, (440, 30), cv2.FONT_HERSHEY_SIMPLEX, 0.8, txt_color, 2)
        if cat != "N/A":
            cv2.putText(display, f"CAT: {cat}", (440, 60), cv2.FONT_HERSHEY_SIMPLEX, 0.7, (0, 255, 255), 2)

        # Dibujar contorno del huevo si fue encontrado
        if found:
            display = egg_detector.draw_detection_overlay(display, cnt, ellipse_or_rect, offset_x=ez_x, offset_y=ez_y)
            try:
                (cx, cy), _, _ = ellipse_or_rect
                medidas_txt = f"{largo_cm:.1f}x{ancho_cm:.1f}cm | {vol_cm3:.1f}cm3"
                cv2.putText(display, medidas_txt, (int(cx) + ez_x - 50, int(cy) + ez_y - 20), cv2.FONT_HERSHEY_SIMPLEX, 0.5, (255, 255, 255), 2)
            except Exception:
                pass

        # Generar imagen de diagnóstico si el modo está activo
        diag_b64 = ""
        global diagnostic_mode
        if diagnostic_mode:
            roi_orig = proc_details.get("roi", display_detector.crop_display(frame))
            if roi_orig is None or roi_orig.size == 0:
                roi_orig = np.zeros((100, 200, 3), dtype=np.uint8)
                
            roi_enh = proc_details.get("enhanced_roi", np.zeros_like(roi_orig))
            if roi_enh is None: roi_enh = np.zeros_like(roi_orig)
            
            roi_thresh = proc_details.get("thresh", np.zeros_like(roi_orig[:,:,0]))
            if roi_thresh is None: roi_thresh = np.zeros_like(roi_orig[:,:,0])
            roi_thresh_color = cv2.cvtColor(roi_thresh, cv2.COLOR_GRAY2BGR)
            
            pred_img = roi_enh.copy()
            if pred_img.shape[:2] != (0,0):
                for ((bx, by, bw, bh), pred, conf) in proc_details.get("predictions", []):
                    color = (0, 255, 0) if conf >= 65.0 else (0, 0, 255)
                    cv2.rectangle(pred_img, (bx, by), (bx+bw, by+bh), color, 2)
                    cv2.putText(pred_img, f"{pred}({conf:.0f}%)", (bx, by - 5), cv2.FONT_HERSHEY_SIMPLEX, 0.4, color, 1)
            
            h_tgt = max(100, roi_orig.shape[0])
            def resz(img):
                if img.size == 0: return np.zeros((h_tgt, 200, 3), dtype=np.uint8)
                return cv2.resize(img, (int(img.shape[1] * (h_tgt / img.shape[0])), h_tgt))
                
            i1, i2, i3, i4 = resz(roi_orig), resz(roi_enh), resz(roi_thresh_color), resz(pred_img)
            
            t_row = np.hstack([i1, i2])
            b_row = np.hstack([i3, i4])
            mw = max(t_row.shape[1], b_row.shape[1])
            t_row = cv2.copyMakeBorder(t_row, 0, 0, 0, mw - t_row.shape[1], cv2.BORDER_CONSTANT)
            b_row = cv2.copyMakeBorder(b_row, 0, 0, 0, mw - b_row.shape[1], cv2.BORDER_CONSTANT)
            
            grid = np.vstack([t_row, b_row])
            
            info = np.zeros((60, grid.shape[1], 3), dtype=np.uint8)
            cv2.putText(info, "1.Orig | 2.Preproc | 3.Segm | 4.CNN", (10, 20), cv2.FONT_HERSHEY_SIMPLEX, 0.5, (255,255,255), 1)
            msg_str = status_msg if raw_w < 0 else "OK"
            if raw_w < 0 and "SIN D" in status_msg: msg_str = "SIN DIGITOS"
            cv2.putText(info, f"Peso: {raw_w}g | Confianza: {raw_conf:.1f}% | Estado: {msg_str}", (10, 45), cv2.FONT_HERSHEY_SIMPLEX, 0.6, (0,255,255), 2)
            
            dashboard = np.vstack([grid, info])
            _, encoded_diag = cv2.imencode('.jpg', dashboard, [int(cv2.IMWRITE_JPEG_QUALITY), 80])
            diag_b64 = base64.b64encode(encoded_diag.tobytes()).decode('utf-8')

        # Codificar JPEG base64
        _, encoded = cv2.imencode('.jpg', display, [int(cv2.IMWRITE_JPEG_QUALITY), 65])
        b64_str = base64.b64encode(encoded.tobytes()).decode('utf-8')

        with frame_lock:
            latest_annotated_b64 = b64_str
            global latest_diagnostic_b64
            latest_diagnostic_b64 = diag_b64

        time.sleep(0.01)

# API REST FLASK



@app.route('/status', methods=['GET'])
def get_status():
    return jsonify(current_state)

@app.route('/feed', methods=['GET'])
def get_feed():
    with frame_lock:
        b64_frame = latest_annotated_b64
    res = current_state.copy()
    res["image_base64"] = b64_frame
    return jsonify(res)

@app.route('/set_diagnostic_mode', methods=['POST'])
def set_diagnostic_mode_api():
    global diagnostic_mode
    data = request.json or {}
    diagnostic_mode = bool(data.get("active", False))
    return jsonify({"success": True, "diagnostic_mode": diagnostic_mode})

@app.route('/feed_diagnostic', methods=['GET'])
def get_feed_diagnostic():
    with frame_lock:
        b64_frame = latest_diagnostic_b64
    return jsonify({"image_base64": b64_frame})

@app.route('/get_config', methods=['GET'])
def get_config():
    cfg = config.data.copy()
    cfg["success"] = True
    cfg["calibration_status"] = calibration_mgr.status
    cfg["pixels_per_cm"] = calibration_mgr.pixels_per_cm
    return jsonify(cfg)

@app.route('/set_calibration_mode', methods=['POST'])
def set_calibration_mode():
    global calibration_mode
    data = request.json or {}
    calibration_mode = bool(data.get("active", False))
    return jsonify({"success": True, "calibration_mode": calibration_mode})

@app.route('/calibrate', methods=['POST'])
def calibrate():
    data = request.json or {}
    ref_size_cm = float(data.get("real_size_cm", 5.0))
    detected_px = float(data.get("detected_pixels", 100.0))

    if detected_px <= 0:
        return jsonify({"success": False, "message": "Dimensión de píxeles inválida."})

    success, msg = calibration_mgr.calibrate_from_reference(
        detected_pixels=detected_px,
        real_size_cm=ref_size_cm,
        image_width=config.get("camera_width", 640),
        image_height=config.get("camera_height", 480),
        camera_idx=camera_mgr.camera_index
    )
    return jsonify({"success": success, "message": msg, "pixels_per_cm": calibration_mgr.pixels_per_cm})

@app.route('/update_config', methods=['POST'])
def update_config():
    data = request.json or {}
    
    if "roi_x" in data: display_detector.roi_x = int(data["roi_x"])
    if "roi_y" in data: display_detector.roi_y = int(data["roi_y"])
    if "roi_w" in data: display_detector.roi_w = max(10, int(data["roi_w"]))
    if "roi_h" in data: display_detector.roi_h = max(10, int(data["roi_h"]))

    if "egg_zone_x" in data: config.data["egg_zone_x"] = int(data["egg_zone_x"])
    if "egg_zone_y" in data: config.data["egg_zone_y"] = int(data["egg_zone_y"])
    if "egg_zone_w" in data: config.data["egg_zone_w"] = max(10, int(data["egg_zone_w"]))
    if "egg_zone_h" in data: config.data["egg_zone_h"] = max(10, int(data["egg_zone_h"]))
    if "parallax_factor" in data: config.data["parallax_factor"] = float(data["parallax_factor"])

    if "pixels_per_cm" in data:
        px_cm = float(data["pixels_per_cm"])
        config.data["pixels_per_cm"] = px_cm
    elif "px_per_mm" in data:
        px_cm = float(data["px_per_mm"]) * 10.0
        config.data["pixels_per_cm"] = px_cm

    config.save()
    return jsonify({"success": True, "config": config.data})

@app.route('/reset_config', methods=['POST'])
def reset_config():
    calibration_mgr.reset_calibration()
    return jsonify({"success": True, "message": "Calibración restablecida."})

@app.route('/move_roi', methods=['POST'])
def move_roi():
    data = request.json or {}
    direction = data.get('direction', '')
    step = data.get('step', 10)
    rx, ry, rw, rh = display_detector.roi_x, display_detector.roi_y, display_detector.roi_w, display_detector.roi_h

    if direction == 'up': ry = max(0, ry - step)
    elif direction == 'down': ry = min(460, ry + step)
    elif direction == 'left': rx = max(0, rx - step)
    elif direction == 'right': rx = min(620, rx + step)
    elif direction == 'expand_w': rw = min(640 - rx, rw + step)
    elif direction == 'shrink_w': rw = max(10, rw - step)
    elif direction == 'expand_h': rh = min(480 - ry, rh + step)
    elif direction == 'shrink_h': rh = max(10, rh - step)

    display_detector.set_roi(rx, ry, rw, rh)
    config.update({"roi_x": rx, "roi_y": ry, "roi_w": rw, "roi_h": rh})
    return jsonify({"success": True, "roi_x": rx, "roi_y": ry, "roi_w": rw, "roi_h": rh})

@app.route('/move_egg_zone', methods=['POST'])
def move_egg_zone():
    data = request.json or {}
    direction = data.get('direction', '')
    step = data.get('step', 15)
    ex, ey, ew, eh = config.get("egg_zone_x", 160), config.get("egg_zone_y", 20), config.get("egg_zone_w", 350), config.get("egg_zone_h", 220)

    if direction == 'up': ey = max(0, ey - step)
    elif direction == 'down': ey = min(460, ey + step)
    elif direction == 'left': ex = max(0, ex - step)
    elif direction == 'right': ex = min(620, ex + step)
    elif direction == 'expand_w': ew = min(640 - ex, ew + step)
    elif direction == 'shrink_w': ew = max(10, ew - step)
    elif direction == 'expand_h': eh = min(480 - ey, eh + step)
    elif direction == 'shrink_h': eh = max(10, eh - step)

    config.update({"egg_zone_x": ex, "egg_zone_y": ey, "egg_zone_w": ew, "egg_zone_h": eh})
    return jsonify({"success": True, "egg_zone_x": ex, "egg_zone_y": ey, "egg_zone_w": ew, "egg_zone_h": eh})

@app.route('/list_cameras', methods=['GET'])
def list_cameras():
    cams = camera_mgr.list_available_cameras()
    return jsonify({"cameras": cams})

@app.route('/switch_camera', methods=['POST'])
def switch_camera():
    data = request.json or {}
    idx = int(data.get('index', 0))
    camera_mgr.open(idx)
    return jsonify({"success": True, "camera_index": idx})

@app.route('/release_camera', methods=['POST'])
def release_camera():
    camera_mgr.release()
    return jsonify({"success": True, "message": "Cámara liberada."})

@app.route('/shutdown', methods=['POST'])
def shutdown_server():
    camera_mgr.release()
    def kill_self():
        time.sleep(0.2)
        os._exit(0)
    threading.Thread(target=kill_self, daemon=True).start()
    return jsonify({"success": True, "message": "Servidor apagándose."})

@app.route('/register', methods=['POST'])
def register():
    current_state["scan_count"] += 1
    egg_data = {
        "id": current_state["scan_count"],
        "weight": current_state["weight"],
        "confidence_pct": current_state["confidence_pct"],
        "category": current_state["category"],
        "largo_cm": current_state["largo_cm"],
        "ancho_cm": current_state["ancho_cm"],
        "volume_cm3": current_state["volume_cm3"],
        "timestamp": datetime.now().strftime("%Y-%m-%d %H:%M:%S")
    }
    current_state["last_scanned"] = egg_data
    current_state["scanned_eggs"].append(egg_data)
    return jsonify({"success": True, "egg": egg_data})

def main():
    proc_thread = threading.Thread(target=processing_loop)
    proc_thread.daemon = True
    proc_thread.start()

    print("[SERVER] Servidor Flask Inteligente de Clasificación iniciado en http://127.0.0.1:5000")
    app.run(host='0.0.0.0', port=5000, debug=False, threaded=True)

if __name__ == '__main__':
    main()
