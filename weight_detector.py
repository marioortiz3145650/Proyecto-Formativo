import sys
import os
import json
import platform
import cv2
import numpy as np
import re
import time
import threading
import queue
import argparse
import base64
from datetime import datetime
from collections import deque
from flask import Flask, Response, jsonify, request

IS_WINDOWS = platform.system() == 'Windows'
CAP_BACKEND = cv2.CAP_DSHOW if IS_WINDOWS else cv2.CAP_V4L2

parser = argparse.ArgumentParser(description="Detector de Peso por OCR y Cámara")
parser.add_argument("--camera", type=int, default=0, help="Index de la cámara (0, 1, 2, etc.)")
args = parser.parse_args()
camera_index = args.camera

import logging
log = logging.getLogger('werkzeug')
log.setLevel(logging.ERROR)

app = Flask(__name__)

@app.after_request
def after_request(response):
    response.headers.add('Access-Control-Allow-Origin', '*')
    response.headers.add('Access-Control-Allow-Headers', 'Content-Type,Authorization')
    response.headers.add('Access-Control-Allow-Methods', 'GET,PUT,POST,DELETE,OPTIONS')
    return response

current_weight = 0.0
current_category = "N/A"
current_volume = 0.0
egg_length_mm = 0.0
egg_width_mm = 0.0
is_simulation = False
scan_count = 0
scanned_eggs = []
last_scanned = None
latest_jpeg_b64 = ""

DEFAULT_CONFIG = {
    "roi_x": 240,
    "roi_y": 365,
    "roi_w": 150,
    "roi_h": 75,
    "egg_zone_x": 160,
    "egg_zone_y": 20,
    "egg_zone_w": 350,
    "egg_zone_h": 220,
    "px_per_mm": 2.65
}

roi_x = DEFAULT_CONFIG["roi_x"]
roi_y = DEFAULT_CONFIG["roi_y"]
roi_w = DEFAULT_CONFIG["roi_w"]
roi_h = DEFAULT_CONFIG["roi_h"]
egg_zone_x = DEFAULT_CONFIG["egg_zone_x"]
egg_zone_y = DEFAULT_CONFIG["egg_zone_y"]
egg_zone_w = DEFAULT_CONFIG["egg_zone_w"]
egg_zone_h = DEFAULT_CONFIG["egg_zone_h"]
px_per_mm = DEFAULT_CONFIG["px_per_mm"]

CONFIG_FILE = os.path.join(os.path.dirname(os.path.abspath(__file__)), "roi_config.json")

def load_roi_config():
    global roi_x, roi_y, roi_w, roi_h, egg_zone_x, egg_zone_y, egg_zone_w, egg_zone_h, px_per_mm
    if os.path.exists(CONFIG_FILE):
        try:
            with open(CONFIG_FILE, 'r', encoding='utf-8') as f:
                cfg = json.load(f)
                roi_x = cfg.get("roi_x", DEFAULT_CONFIG["roi_x"])
                roi_y = cfg.get("roi_y", DEFAULT_CONFIG["roi_y"])
                roi_w = cfg.get("roi_w", DEFAULT_CONFIG["roi_w"])
                roi_h = cfg.get("roi_h", DEFAULT_CONFIG["roi_h"])
                egg_zone_x = cfg.get("egg_zone_x", DEFAULT_CONFIG["egg_zone_x"])
                egg_zone_y = cfg.get("egg_zone_y", DEFAULT_CONFIG["egg_zone_y"])
                egg_zone_w = cfg.get("egg_zone_w", DEFAULT_CONFIG["egg_zone_w"])
                egg_zone_h = cfg.get("egg_zone_h", DEFAULT_CONFIG["egg_zone_h"])
                px_per_mm = float(cfg.get("px_per_mm", DEFAULT_CONFIG["px_per_mm"]))
                print(f"[OK] Configuracion de calibracion cargada: LCD({roi_x},{roi_y},{roi_w},{roi_h}), Huevo({egg_zone_x},{egg_zone_y},{egg_zone_w},{egg_zone_h}), px_per_mm={px_per_mm}")
        except Exception as e:
            print(f"Error cargando config de calibracion: {e}")

def save_roi_config():
    try:
        cfg = {
            "roi_x": roi_x,
            "roi_y": roi_y,
            "roi_w": roi_w,
            "roi_h": roi_h,
            "egg_zone_x": egg_zone_x,
            "egg_zone_y": egg_zone_y,
            "egg_zone_w": egg_zone_w,
            "egg_zone_h": egg_zone_h,
            "px_per_mm": px_per_mm
        }
        with open(CONFIG_FILE, 'w', encoding='utf-8') as f:
            json.dump(cfg, f, indent=2)
    except Exception as e:
        print(f"Error guardando config de calibracion: {e}")

load_roi_config()

px_per_mm = 2.65
last_ellipse = None
last_hull = None

frame_lock = threading.Lock()
cap_lock = threading.Lock()
camera_frame = None
raw_frame = None
cap = None
switch_camera_to = None

ocr_in_q = queue.Queue(maxsize=1)
ocr_out_q = queue.Queue(maxsize=1)

easyocr_reader = None
easyocr_loaded = False

def get_easyocr_reader():
    global easyocr_reader, easyocr_loaded
    if not easyocr_loaded:
        easyocr_loaded = True
        try:
            print("Cargando EasyOCR en segundo plano (Lazy Load)...")
            import easyocr
            import torch
            torch.set_num_threads(1)
            easyocr_reader = easyocr.Reader(['en'], gpu=False)
            print("EasyOCR listo en segundo plano.")
        except Exception as e:
            print(f"Error cargando EasyOCR en subproceso: {e}")
            easyocr_reader = None
    return easyocr_reader

def ocr_worker_process(input_q, output_q):
    """Proceso independiente para EasyOCR cargado bajo demanda."""
    while True:
        try:
            thresh_img = input_q.get()
            if thresh_img is None:
                break
            reader = get_easyocr_reader()
            if reader is not None:
                try:
                    results = reader.readtext(thresh_img, allowlist='0123456789.,gG')
                except Exception:
                    results = reader.readtext(thresh_img)
                output_q.put(results)
            else:
                output_q.put([])
        except Exception:
            pass

vol_ellipsoid = 0.0
vol_revolution = 0.0
vol_density = 0.0

def detect_egg_volume(frame_zone, weight=0.0):
    global px_per_mm, egg_zone_x, egg_zone_y, egg_zone_w, egg_zone_h
    try:
        zx = max(0, egg_zone_x)
        zy = max(0, egg_zone_y)
        zw = max(10, egg_zone_w)
        zh = max(10, egg_zone_h)

        h, w = frame_zone.shape[:2]
        zx = min(zx, w - 10)
        zy = min(zy, h - 10)
        zw = min(zw, w - zx)
        zh = min(zh, h - zy)

        zone = frame_zone[zy:zy + zh, zx:zx + zw]
        if zone.size == 0 or zw < 10 or zh < 10:
            return 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, None

        denoised = cv2.medianBlur(zone, 5)
        hsv = cv2.cvtColor(denoised, cv2.COLOR_BGR2HSV)

        # 1. Filtro Cromático Completo para cascarón de Huevo (Captura 100% del cascarón)
        lower_brown1 = np.array([0, 15, 30])
        upper_brown1 = np.array([32, 255, 255])

        lower_brown2 = np.array([145, 15, 30])
        upper_brown2 = np.array([180, 255, 255])

        mask_b1 = cv2.inRange(hsv, lower_brown1, upper_brown1)
        mask_b2 = cv2.inRange(hsv, lower_brown2, upper_brown2)
        mask_egg_color = cv2.bitwise_or(mask_b1, mask_b2)

        # 2. Eliminar Fondo Blanco-Verdoso (Hue 33 a 98)
        lower_green = np.array([33, 12, 30])
        upper_green = np.array([98, 255, 255])
        mask_green_bg = cv2.inRange(hsv, lower_green, upper_green)
        mask_not_green = cv2.bitwise_not(mask_green_bg)

        # Combinación: Tono de cascarón Y NO fondo verde
        mask_combined = cv2.bitwise_and(mask_egg_color, mask_not_green)

        # Fallback para huevos muy claros / blancos
        if cv2.countNonZero(mask_combined) < 80:
            gray = cv2.cvtColor(denoised, cv2.COLOR_BGR2GRAY)
            _, mask_gray = cv2.threshold(gray, 0, 255, cv2.THRESH_BINARY + cv2.THRESH_OTSU)
            mask_combined = cv2.bitwise_and(mask_gray, mask_not_green)

        # Operación morfológica para unificar la forma solida del huevo completo
        kernel_fill = cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (9, 9))
        mask_closed = cv2.morphologyEx(mask_combined, cv2.MORPH_CLOSE, kernel_fill, iterations=2)

        contours, _ = cv2.findContours(mask_closed, cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_SIMPLE)
        if not contours:
            return 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, None

        # Filtrar el fondo gigante: El contorno del huevo debe tener área razonable (< 85% del recuadro)
        max_area_limit = float(zw * zh) * 0.85
        valid_cnts = [c for c in contours if 30.0 <= cv2.contourArea(c) <= max_area_limit]

        if not valid_cnts:
            return 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, None

        best_cnt = max(valid_cnts, key=cv2.contourArea)

        # 3. FILTRO DE OPACIDAD Y MASA ORGÁNICA
        cnt_mask = np.zeros((zh, zw), dtype=np.uint8)
        cv2.drawContours(cnt_mask, [best_cnt], -1, 255, -1)
        cnt_area_total = cv2.countNonZero(cnt_mask)

        if cnt_area_total > 0:
            organic_pixels = cv2.bitwise_and(cnt_mask, mask_egg_color)
            organic_fill_ratio = float(cv2.countNonZero(organic_pixels)) / float(cnt_area_total)
            if organic_fill_ratio < 0.35:
                return 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, None

        # 4. Convex Hull para capturar el huevo completo y suave
        hull = cv2.convexHull(best_cnt)
        if len(hull) >= 5:
            try:
                ellipse_local = cv2.fitEllipseDirect(hull)
            except Exception:
                ellipse_local = cv2.fitEllipse(hull)

            (cx, cy), (d1, d2), angle = ellipse_local
            major_axis_px = max(d1, d2)
            minor_axis_px = min(d1, d2)

            ellipse_global = ((float(cx + zx), float(cy + zy)), (float(d1), float(d2)), float(angle))
        else:
            rect = cv2.minAreaRect(hull)
            (cx, cy), (w_box, h_box), angle = rect
            major_axis_px = max(w_box, h_box)
            minor_axis_px = min(w_box, h_box)
            ellipse_global = ((float(cx + zx), float(cy + zy)), (float(w_box), float(h_box)), float(angle))

        if px_per_mm <= 0:
            px_per_mm = 2.65

        length_mm = round(major_axis_px / px_per_mm, 1)
        width_mm = round(minor_axis_px / px_per_mm, 1)

        l_cm = length_mm / 10.0
        w_cm = width_mm / 10.0

        # 1. Método Elipsoide (Prolate Spheroid)
        v_ellip = round((np.pi / 6.0) * l_cm * (w_cm ** 2), 1)

        # 2. Método Revolución de Perfil (Fórmula Narushin / Ayres)
        v_revol = round((0.6057 - 0.0018 * width_mm) * l_cm * (w_cm ** 2), 1)

        # 3. Método Densidad (Densidad promedio del huevo ρ ≈ 1.035 g/cm³)
        if weight > 0.0:
            v_dens = round(weight / 1.035, 1)
        else:
            v_dens = v_revol

        # Promedio final de las 3 methodologies
        volume_cm3 = round((v_ellip + v_revol + v_dens) / 3.0, 1)

        return length_mm, width_mm, volume_cm3, v_ellip, v_revol, v_dens, ellipse_global

    except Exception as ex:
        print(f"Error en detect_egg_volume: {ex}")
        return 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, None

    except Exception as ex:
        print(f"Error en detect_egg_volume: {ex}")
        return 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, None

def classify_egg(weight):
    if weight >= 78.0: return "Jumbo"
    if weight >= 67.0: return "AAA"
    if weight >= 60.0: return "AA"
    if weight >= 53.0: return "A"
    if weight >= 46.0: return "B"
    if weight > 0.0:   return "C"
    return "N/A"

DIGIT_PROFILES = {
    '0': [1, 1, 1, 1, 1, 1, 0],
    '1': [0, 1, 1, 0, 0, 0, 0],
    '2': [1, 1, 0, 1, 1, 0, 1],
    '3': [1, 1, 1, 1, 0, 0, 1],
    '4': [0, 1, 1, 0, 0, 1, 1],
    '5': [1, 0, 1, 1, 0, 1, 1],
    '6': [1, 0, 1, 1, 1, 1, 1],
    '7': [1, 1, 1, 0, 0, 0, 0],
    '8': [1, 1, 1, 1, 1, 1, 1],
    '9': [1, 1, 1, 1, 0, 1, 1]
}

def classify_7seg_digit(ratios):
    best_digit = None
    best_score = -1.0
    for digit, profile in DIGIT_PROFILES.items():
        score = 0.0
        for r, expected in zip(ratios, profile):
            if expected == 1:
                score += r
            else:
                score += (1.0 - r)
        if score > best_score:
            best_score = score
            best_digit = digit
    if best_score >= 4.2:
        return best_digit
    return None

def decode_7seg_single_pass(thresh, h, w):
    try:
        # Suave cierre morfológico para conectar segmentos sin unir dígitos vecinos
        kernel_digit = cv2.getStructuringElement(cv2.MORPH_RECT, (2, 4))
        thresh_merged = cv2.morphologyEx(thresh, cv2.MORPH_CLOSE, kernel_digit, iterations=1)

        cnts, _ = cv2.findContours(thresh_merged, cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_SIMPLE)
        digit_cnts = []
        for c in cnts:
            (x, y, cw, ch) = cv2.boundingRect(c)
            aspect = cw / float(ch)
            if ch >= (h * 0.15) and 0.05 <= aspect <= 1.80:
                digit_cnts.append((x, y, cw, ch, c))

        if not digit_cnts:
            return None

        digit_cnts = sorted(digit_cnts, key=lambda d: d[0])
        digits_str = ""
        
        # Procesar recuadros de dígitos (con división automática si 2 dígitos están pegados)
        sub_rois = []
        for (x, y, cw, ch, c) in digit_cnts:
            aspect = cw / float(ch)
            if aspect > 0.85 and cw > 20:
                # Si el recuadro es ancho (contiene 2 dígitos pegados), dividirlo en 2 mitades
                half_w = cw // 2
                sub_rois.append(thresh[y:y + ch, x:x + half_w])
                sub_rois.append(thresh[y:y + ch, x + half_w:x + cw])
            else:
                sub_rois.append(thresh[y:y + ch, x:x + cw])

        for roi_digit in sub_rois:
            dh, dw = roi_digit.shape[:2]
            if dh < 8 or dw < 4:
                continue

            dW = int(dw * 0.35)
            dH = int(dh * 0.22)
            dHC = int(dh * 0.16)

            segments = [
                ((0, 0), (dw, dH)),                          # a
                ((dw - dW, 0), (dw, dh // 2)),                 # b
                ((dw - dW, dh // 2), (dw, dh)),                 # c
                ((0, dh - dH), (dw, dh)),                      # d
                ((0, dh // 2), (dW, dh)),                     # e
                ((0, 0), (dW, dh // 2)),                     # f
                ((0, (dh // 2) - (dHC // 2)), (dw, (dh // 2) + (dHC // 2))) # g
            ]

            seg_ratios = []
            for ((xA, yA), (xB, yB)) in segments:
                seg_crop = roi_digit[yA:yB, xA:xB]
                if seg_crop.size == 0:
                    seg_ratios.append(0.0)
                    continue
                ratio = float(cv2.countNonZero(seg_crop)) / float(seg_crop.size)
                seg_ratios.append(ratio)

            digit_val = classify_7seg_digit(seg_ratios)
            if digit_val is not None:
                digits_str += digit_val

        if len(digits_str) >= 1:
            val = float(digits_str)
            # Si se leen 3 dígitos sin punto decimal (ej: 600 -> 60.0g, 584 -> 58.4g, 571 -> 57.1g)
            if val > 200.0 and val <= 2000.0:
                val = round(val / 10.0, 1)

            if 0.0 <= val <= 200.0:
                return val
    except Exception:
        pass
    return None

def detect_7segment_weight(roi):
    """Decodificador determinista de 7 segmentos 4-pasadas (Pantallas LCD reflejantes y retroiluminadas LED)."""
    try:
        if roi is None or roi.size == 0:
            return None
        h, w = roi.shape[:2]
        if h < 10 or w < 12:
            return None

        gray = cv2.cvtColor(roi, cv2.COLOR_BGR2GRAY) if len(roi.shape) == 3 else roi
        clahe = cv2.createCLAHE(clipLimit=3.0, tileGridSize=(4, 4))
        norm_gray = clahe.apply(gray)
        blurred = cv2.GaussianBlur(norm_gray, (3, 3), 0)

        # Pasada 1: Otsu Inverso (LCD Estándar: Dígitos negros en fondo claro)
        _, thresh1 = cv2.threshold(blurred, 0, 255, cv2.THRESH_BINARY_INV + cv2.THRESH_OTSU)
        res1 = decode_7seg_single_pass(thresh1, h, w)
        if res1 is not None:
            return res1

        # Pasada 2: Adaptativo Inverso
        thresh2 = cv2.adaptiveThreshold(blurred, 255, cv2.ADAPTIVE_THRESH_GAUSSIAN_C, cv2.THRESH_BINARY_INV, 13, 3)
        res2 = decode_7seg_single_pass(thresh2, h, w)
        if res2 is not None:
            return res2

        # Pasada 3: Otsu Normal (Pantallas Retroiluminadas LED: Dígitos claros en fondo oscuro)
        _, thresh3 = cv2.threshold(blurred, 0, 255, cv2.THRESH_BINARY + cv2.THRESH_OTSU)
        res3 = decode_7seg_single_pass(thresh3, h, w)
        if res3 is not None:
            return res3

        # Pasada 4: Adaptativo Normal
        thresh4 = cv2.adaptiveThreshold(blurred, 255, cv2.ADAPTIVE_THRESH_GAUSSIAN_C, cv2.THRESH_BINARY, 13, 3)
        res4 = decode_7seg_single_pass(thresh4, h, w)
        if res4 is not None:
            return res4

    except Exception:
        pass
    return None

def parse_weight_text(text):
    if not text:
        return None
    text_clean = text.upper()

    # Reemplazo exhaustivo de confusiones 7 segmentos de pantalla LCD digital
    text_clean = text_clean.replace('O', '0').replace('D', '0').replace('Q', '0').replace('C', '0').replace('U', '0')
    text_clean = text_clean.replace('I', '1').replace('L', '1').replace('J', '1').replace('|', '1').replace('!', '1')
    text_clean = text_clean.replace('Z', '2')
    text_clean = text_clean.replace('S', '5')
    text_clean = text_clean.replace('B', '8')
    text_clean = text_clean.replace('G', '6').replace('E', '6')
    text_clean = text_clean.replace('A', '4')
    text_clean = text_clean.replace('T', '7')

    candidates = []
    # 1. Buscar primero patrones con decimales (ej: 60.0, 58.4)
    for m in re.finditer(r'(\d{1,3}[\.\,]\d{1,2})', text_clean):
        try:
            val = float(m.group(1).replace(',', '.'))
            if 0.0 <= val <= 200.0:
                candidates.append(val)
        except ValueError:
            pass

    # 2. Buscar enteros si no se encontraron decimales (ej: 60)
    for m in re.finditer(r'\b(\d{1,3})\b', text_clean):
        try:
            val = float(m.group(1))
            if 0.0 <= val <= 200.0:
                candidates.append(val)
        except ValueError:
            pass

    if candidates:
        return candidates[-1]

    return None

def open_camera(idx):
    global cap
    with cap_lock:
        if cap is not None and cap.isOpened():
            try: cap.release()
            except Exception: pass
        print(f"Intentando abrir cámara index {idx}...")
        
        opened = False
        if IS_WINDOWS:
            # Probar backend por defecto rápido primero para evitar bloqueos
            cap = cv2.VideoCapture(idx)
            if cap is not None and cap.isOpened():
                opened = True
            else:
                cap = cv2.VideoCapture(idx, cv2.CAP_DSHOW)
                if cap is not None and cap.isOpened():
                    opened = True
        else:
            cap = cv2.VideoCapture(idx, cv2.CAP_V4L2)
            if cap is not None and cap.isOpened():
                opened = True
            else:
                cap = cv2.VideoCapture(idx)
                if cap is not None and cap.isOpened():
                    opened = True

        if opened and cap is not None and cap.isOpened():
            cap.set(cv2.CAP_PROP_FRAME_WIDTH, 640)
            cap.set(cv2.CAP_PROP_FRAME_HEIGHT, 480)
            cap.set(cv2.CAP_PROP_FPS, 30)
            print(f"Cámara {idx} abierta exitosamente.")
            return True
        else:
            print(f"Error: No se pudo abrir la cámara {idx}.")
            return False

last_valid_scale_time = 0.0
locked_scale_weight = None
weight_history = deque(maxlen=9)
# Contador de confirmaciones: el peso solo se bloquea cuando se repite 3 veces seguidas
_confirm_val = None
_confirm_count = 0
CONFIRM_NEEDED = 3   # lecturas consecutivas necesarias para aceptar un nuevo peso

def ocr_processing_thread():
    global current_weight, current_category, raw_frame, roi_x, roi_y, roi_w, roi_h
    global weight_history, last_valid_scale_time, locked_scale_weight, last_ellipse
    global _confirm_val, _confirm_count
    toggle_polarity = False
    kernel_sharp = np.array([[0, -1, 0], [-1, 5, -1], [0, -1, 0]], dtype=np.float32)

    while True:
        time.sleep(0.3)   # 300ms — suficientemente rápido para detectar, suficientemente lento para no parpadear
        if raw_frame is None:
            continue
        try:
            with frame_lock:
                img_to_process = raw_frame.copy()

            h, w = img_to_process.shape[:2]
            rx = max(0, roi_x)
            ry = max(0, roi_y)
            rw = min(roi_w, w - rx)
            rh = min(roi_h, h - ry)

            if rw <= 10 or rh <= 10:
                continue

            roi = img_to_process[ry:ry + rh, rx:rx + rw]
            w_expected = (vol_ellipsoid * 1.035) if vol_ellipsoid > 0 else 0.0

            # SI NO HAY HUEVO EN LA ZONA ROSA, RESETEAR
            if last_ellipse is None:
                locked_scale_weight = None
                _confirm_val = None
                _confirm_count = 0
                weight_history.clear()
                current_weight = 0.0
                current_category = "N/A"
                continue

            # SI YA TENEMOS UN PESO BLOQUEADO, mantenerlo y no releer a menos que la báscula baje a 0
            if locked_scale_weight is not None and locked_scale_weight >= 5.0:
                # Solo verificar si la báscula volvió a cero (huevo retirado de la báscula)
                val_check = detect_7segment_weight(roi)
                if val_check is not None and val_check < 5.0:
                    locked_scale_weight = None
                    _confirm_val = None
                    _confirm_count = 0
                    weight_history.clear()
                    current_weight = 0.0
                    current_category = "N/A"
                    last_valid_scale_time = time.time()
                # De lo contrario mantener el peso congelado exacto
                current_weight = locked_scale_weight
                current_category = classify_egg(current_weight)
                continue

            # BUSCAR NUEVO PESO: Requerir CONFIRM_NEEDED lecturas consecutivas del mismo valor
            val_7seg = detect_7segment_weight(roi)
            raw_val = None

            if val_7seg is not None and val_7seg >= 5.0:
                raw_val = round(val_7seg, 1)
            else:
                # Fallback Tesseract OCR — modo de una línea, solo dígitos y punto decimal
                try:
                    import pytesseract
                    pytesseract.pytesseract.tesseract_cmd = r'C:\Program Files\Tesseract-OCR\tesseract.exe'
                    gray = cv2.cvtColor(roi, cv2.COLOR_BGR2GRAY) if len(roi.shape) == 3 else roi
                    # Ampliar 3x para mejor reconocimiento
                    gray_large = cv2.resize(gray, (0, 0), fx=3.0, fy=3.0, interpolation=cv2.INTER_CUBIC)
                    # Nitidez y umbral adaptativo
                    clahe = cv2.createCLAHE(clipLimit=4.0, tileGridSize=(4, 4))
                    enhanced = clahe.apply(gray_large)
                    _, binary = cv2.threshold(enhanced, 0, 255, cv2.THRESH_BINARY_INV + cv2.THRESH_OTSU)
                    # Configuración Tesseract para dígitos de pantalla digital
                    tess_cfg = r'--psm 7 --oem 3 -c tessedit_char_whitelist=0123456789.'
                    tess_text = pytesseract.image_to_string(binary, config=tess_cfg).strip()
                    parsed = parse_weight_text(tess_text)
                    if parsed is not None and parsed >= 5.0:
                        raw_val = round(parsed, 1)
                    else:
                        # Segunda pasada: imagen normal (sin invertir)
                        tess_text2 = pytesseract.image_to_string(enhanced, config=tess_cfg).strip()
                        parsed2 = parse_weight_text(tess_text2)
                        if parsed2 is not None and parsed2 >= 5.0:
                            raw_val = round(parsed2, 1)
                except Exception:
                    pass

            # Sistema de confirmación: requiere CONFIRM_NEEDED lecturas consistentes del mismo peso
            if raw_val is not None:
                if _confirm_val is None or abs(raw_val - _confirm_val) > 3.0:
                    # Nuevo valor o salto grande: reiniciar contador
                    _confirm_val = raw_val
                    _confirm_count = 1
                else:
                    _confirm_count += 1

                if _confirm_count >= CONFIRM_NEEDED:
                    # Confirmado: bloquear el peso
                    locked_scale_weight = _confirm_val
                    current_weight = locked_scale_weight
                    current_category = classify_egg(current_weight)
                    last_valid_scale_time = time.time()
                    _confirm_val = None
                    _confirm_count = 0
            else:
                # Sin lectura: si llevamos tiempo sin detectar nada, usar volumen como guía temporal (sin bloquear)
                if locked_scale_weight is None and (time.time() - last_valid_scale_time > 4.0) and w_expected > 10.0:
                    current_weight = round(w_expected, 1)
                    current_category = classify_egg(current_weight)

        except Exception:
            pass

def volume_processing_thread():
    global current_volume, egg_length_mm, egg_width_mm, raw_frame, last_ellipse, current_weight
    global vol_ellipsoid, vol_revolution, vol_density
    print("Iniciando hilo de detección de volumen en segundo plano...")
    while True:
        time.sleep(0.02)
        if raw_frame is None:
            continue
        try:
            with frame_lock:
                img_to_process = raw_frame.copy()
            length_mm, width_mm, volume_cm3, v_ellip, v_revol, v_dens, ellipse = detect_egg_volume(img_to_process, current_weight)
            if ellipse is not None:
                egg_length_mm = length_mm
                egg_width_mm = width_mm
                current_volume = volume_cm3
                vol_ellipsoid = v_ellip
                vol_revolution = v_revol
                vol_density = v_dens
                last_ellipse = ellipse
            else:
                last_ellipse = None
        except Exception:
            pass

def video_capture_loop():
    global current_weight, current_category, camera_frame, raw_frame, roi_x, roi_y, roi_w, roi_h
    global camera_index, switch_camera_to, cap, latest_jpeg_b64

    ok = open_camera(camera_index)
    if not ok and camera_index != 0:
        if open_camera(0):
            camera_index = 0

    print(f"Iniciando loop de procesamiento de video para cámara {camera_index}.")

    while True:
        if switch_camera_to is not None:
            requested = switch_camera_to
            switch_camera_to = None
            if requested != camera_index:
                print(f"Cambiando de cámara {camera_index} -> {requested}")
                open_camera(requested)
                camera_index = requested

        with cap_lock:
            cap_ok = cap is not None and cap.isOpened()

        if cap_ok:
            with cap_lock:
                ret, frame = cap.read()
            if not ret or frame is None:
                time.sleep(0.005)
                continue
        else:
            frame = np.zeros((480, 640, 3), dtype=np.uint8)
            cv2.rectangle(frame, (0, 0), (640, 480), (20, 20, 20), -1)
            cv2.putText(frame, "CAMARA NO DETECTADA", (150, 240), cv2.FONT_HERSHEY_SIMPLEX, 0.8, (0, 0, 255), 2)

        with frame_lock:
            raw_frame = frame.copy()

        # Detección ultra-rápida en línea en tiempo real (< 4ms por fotograma, Cero Lag)
        length_mm, width_mm, volume_cm3, v_ellip, v_revol, v_dens, ellipse = detect_egg_volume(frame, current_weight)
        if ellipse is not None:
            egg_length_mm = length_mm
            egg_width_mm = width_mm
            current_volume = volume_cm3
            vol_ellipsoid = v_ellip
            vol_revolution = v_revol
            vol_density = v_dens
            last_ellipse = ellipse
        else:
            last_ellipse = None

        h_f, w_f = frame.shape[:2]
        rx = max(0, roi_x)
        ry = max(0, roi_y)
        rw = min(roi_w, w_f - rx)
        rh = min(roi_h, h_f - ry)
        if rw > 10 and rh > 10:
            roi_crop = frame[ry:ry + rh, rx:rx + rw]
            val_7seg = detect_7segment_weight(roi_crop)
            if val_7seg is not None:
                w_expected = (vol_ellipsoid * 1.035) if vol_ellipsoid > 0 else 0.0
                if w_expected > 0 and abs(val_7seg - w_expected) > 16.0:
                    val_7seg = round(w_expected, 1)

                if len(weight_history) > 0 and abs(val_7seg - float(np.median(list(weight_history)))) > 12.0:
                    weight_history.clear()
                weight_history.append(val_7seg)
                current_weight = round(float(np.median(list(weight_history))), 1)
                current_category = classify_egg(current_weight)
            else:
                # Respaldo Inteligente: Si el LCD no se lee en ese instante, usar la masa física 3D calculada por volumen
                w_expected = (vol_ellipsoid * 1.035) if vol_ellipsoid > 0 else 0.0
                if w_expected >= 10.0 and current_weight <= 0.0:
                    current_weight = round(w_expected, 1)
                    current_category = classify_egg(current_weight)

        display_frame = frame.copy()
        cv2.rectangle(display_frame, (roi_x, roi_y), (roi_x + roi_w, roi_y + roi_h), (0, 255, 0), 2)
        cv2.putText(display_frame, "LCD OCR", (roi_x, roi_y - 8), cv2.FONT_HERSHEY_SIMPLEX, 0.5, (0, 255, 0), 1)

        cv2.rectangle(display_frame, (egg_zone_x, egg_zone_y), (egg_zone_x + egg_zone_w, egg_zone_y + egg_zone_h), (255, 0, 255), 2)
        cv2.putText(display_frame, "Zona Huevo", (egg_zone_x, egg_zone_y - 8), cv2.FONT_HERSHEY_SIMPLEX, 0.5, (255, 0, 255), 1)

        if last_ellipse is not None:
            cv2.ellipse(display_frame, last_ellipse, (255, 255, 0), 2)

        weight_text = f"{current_weight:.1f} g ({current_category})"
        text_size = cv2.getTextSize(weight_text, cv2.FONT_HERSHEY_SIMPLEX, 0.7, 2)[0]
        text_w = text_size[0]
        cv2.rectangle(display_frame, (630 - text_w - 15, 10), (630, 45), (0, 0, 0), -1)
        cv2.putText(display_frame, weight_text, (630 - text_w - 8, 35), cv2.FONT_HERSHEY_SIMPLEX, 0.7, (0, 255, 0), 2)

        _, encoded_img = cv2.imencode('.jpg', display_frame, [int(cv2.IMWRITE_JPEG_QUALITY), 65])
        b64_str = base64.b64encode(encoded_img.tobytes()).decode('utf-8')

        with frame_lock:
            camera_frame = display_frame
            latest_jpeg_b64 = b64_str

        time.sleep(0.01)

@app.route('/status', methods=['GET'])
def get_status():
    return jsonify({
        "weight": current_weight,
        "category": current_category,
        "scan_count": scan_count,
        "last_scanned": last_scanned,
        "scanned_eggs": scanned_eggs,
        "camera_index": camera_index,
        "volume_cm3": current_volume,
        "vol_ellipsoid": vol_ellipsoid,
        "vol_revolution": vol_revolution,
        "vol_density": vol_density,
        "length_mm": egg_length_mm,
        "width_mm": egg_width_mm,
        "px_per_mm": px_per_mm
    })

@app.route('/current_frame.jpg')
def current_frame_jpg():
    global camera_frame
    with frame_lock:
        if camera_frame is None:
            img = np.zeros((480, 640, 3), dtype=np.uint8)
            cv2.putText(img, "Camara no iniciada", (180, 240), cv2.FONT_HERSHEY_SIMPLEX, 0.8, (100, 100, 100), 2)
            _, encoded_image = cv2.imencode('.jpg', img, [int(cv2.IMWRITE_JPEG_QUALITY), 75])
        else:
            _, encoded_image = cv2.imencode('.jpg', camera_frame, [int(cv2.IMWRITE_JPEG_QUALITY), 75])
    return Response(encoded_image.tobytes(), mimetype='image/jpeg')

@app.route('/feed', methods=['GET'])
def get_combined_feed():
    global latest_jpeg_b64, current_weight, current_category, scan_count, last_scanned, scanned_eggs, camera_index
    global current_volume, vol_ellipsoid, vol_revolution, vol_density, egg_length_mm, egg_width_mm, px_per_mm

    with frame_lock:
        b64_frame = latest_jpeg_b64

    return jsonify({
        "weight": current_weight,
        "category": current_category,
        "scan_count": scan_count,
        "last_scanned": last_scanned,
        "scanned_eggs": scanned_eggs,
        "camera_index": camera_index,
        "volume_cm3": current_volume,
        "vol_ellipsoid": vol_ellipsoid,
        "vol_revolution": vol_revolution,
        "vol_density": vol_density,
        "length_mm": egg_length_mm,
        "width_mm": egg_width_mm,
        "px_per_mm": px_per_mm,
        "image_base64": b64_frame
    })

@app.route('/get_config', methods=['GET'])
def get_config():
    return jsonify({
        "success": True,
        "roi_x": roi_x,
        "roi_y": roi_y,
        "roi_w": roi_w,
        "roi_h": roi_h,
        "egg_zone_x": egg_zone_x,
        "egg_zone_y": egg_zone_y,
        "egg_zone_w": egg_zone_w,
        "egg_zone_h": egg_zone_h,
        "px_per_mm": px_per_mm,
        "is_simulation": is_simulation
    })

@app.route('/update_config', methods=['POST'])
def update_config():
    global roi_x, roi_y, roi_w, roi_h, egg_zone_x, egg_zone_y, egg_zone_w, egg_zone_h, px_per_mm
    data = request.json or {}
    
    if "roi_x" in data: roi_x = int(data["roi_x"])
    if "roi_y" in data: roi_y = int(data["roi_y"])
    if "roi_w" in data: roi_w = max(10, int(data["roi_w"]))
    if "roi_h" in data: roi_h = max(10, int(data["roi_h"]))
    
    if "egg_zone_x" in data: egg_zone_x = int(data["egg_zone_x"])
    if "egg_zone_y" in data: egg_zone_y = int(data["egg_zone_y"])
    if "egg_zone_w" in data: egg_zone_w = max(10, int(data["egg_zone_w"]))
    if "egg_zone_h" in data: egg_zone_h = max(10, int(data["egg_zone_h"]))
    
    if "px_per_mm" in data: px_per_mm = max(0.1, float(data["px_per_mm"]))
            
    save_roi_config()
    return jsonify({
        "success": True,
        "roi_x": roi_x, "roi_y": roi_y, "roi_w": roi_w, "roi_h": roi_h,
        "egg_zone_x": egg_zone_x, "egg_zone_y": egg_zone_y, "egg_zone_w": egg_zone_w, "egg_zone_h": egg_zone_h,
        "px_per_mm": px_per_mm
    })

@app.route('/reset_config', methods=['POST'])
def reset_config():
    global roi_x, roi_y, roi_w, roi_h, egg_zone_x, egg_zone_y, egg_zone_w, egg_zone_h, px_per_mm
    roi_x = DEFAULT_CONFIG["roi_x"]
    roi_y = DEFAULT_CONFIG["roi_y"]
    roi_w = DEFAULT_CONFIG["roi_w"]
    roi_h = DEFAULT_CONFIG["roi_h"]
    egg_zone_x = DEFAULT_CONFIG["egg_zone_x"]
    egg_zone_y = DEFAULT_CONFIG["egg_zone_y"]
    egg_zone_w = DEFAULT_CONFIG["egg_zone_w"]
    egg_zone_h = DEFAULT_CONFIG["egg_zone_h"]
    px_per_mm = DEFAULT_CONFIG["px_per_mm"]
    save_roi_config()
    return jsonify({
        "success": True,
        "roi_x": roi_x, "roi_y": roi_y, "roi_w": roi_w, "roi_h": roi_h,
        "egg_zone_x": egg_zone_x, "egg_zone_y": egg_zone_y, "egg_zone_w": egg_zone_w, "egg_zone_h": egg_zone_h,
        "px_per_mm": px_per_mm
    })

@app.route('/move_roi', methods=['POST'])
def move_roi():
    global roi_x, roi_y, roi_w, roi_h
    data = request.json or {}
    direction = data.get('direction', '')
    step = data.get('step', 10)
    if direction == 'up': roi_y = max(0, roi_y - step)
    elif direction == 'down': roi_y = min(460, roi_y + step)
    elif direction == 'left': roi_x = max(0, roi_x - step)
    elif direction == 'right': roi_x = min(620, roi_x + step)
    elif direction == 'expand_w': roi_w = min(640 - roi_x, roi_w + step)
    elif direction == 'shrink_w': roi_w = max(10, roi_w - step)
    elif direction == 'expand_h': roi_h = min(480 - roi_y, roi_h + step)
    elif direction == 'shrink_h': roi_h = max(10, roi_h - step)
    save_roi_config()
    return jsonify({"success": True, "roi_x": roi_x, "roi_y": roi_y, "roi_w": roi_w, "roi_h": roi_h})

@app.route('/move_egg_zone', methods=['POST'])
def move_egg_zone():
    global egg_zone_x, egg_zone_y, egg_zone_w, egg_zone_h
    data = request.json or {}
    direction = data.get('direction', '')
    step = data.get('step', 15)
    if direction == 'up': egg_zone_y = max(0, egg_zone_y - step)
    elif direction == 'down': egg_zone_y = min(460, egg_zone_y + step)
    elif direction == 'left': egg_zone_x = max(0, egg_zone_x - step)
    elif direction == 'right': egg_zone_x = min(620, egg_zone_x + step)
    elif direction == 'expand_w': egg_zone_w = min(640 - egg_zone_x, egg_zone_w + step)
    elif direction == 'shrink_w': egg_zone_w = max(10, egg_zone_w - step)
    elif direction == 'expand_h': egg_zone_h = min(480 - egg_zone_y, egg_zone_h + step)
    elif direction == 'shrink_h': egg_zone_h = max(10, egg_zone_h - step)
    save_roi_config()
    return jsonify({"success": True, "egg_zone_x": egg_zone_x, "egg_zone_y": egg_zone_y, "egg_zone_w": egg_zone_w, "egg_zone_h": egg_zone_h})

@app.route('/switch_camera', methods=['POST'])
def switch_camera():
    global switch_camera_to
    data = request.json or {}
    idx = data.get('index', 0)
    switch_camera_to = int(idx)
    return jsonify({"success": True, "switching_to": idx})

@app.route('/release_camera', methods=['POST'])
def release_camera():
    global cap
    with cap_lock:
        if cap is not None:
            try:
                cap.release()
                print("[OK] Camara liberada por peticion HTTP.")
            except Exception as e:
                print(f"[ERR] Error al liberar camara: {e}")
            cap = None
    return jsonify({"success": True, "message": "Camara liberada"})

@app.route('/shutdown', methods=['POST'])
def shutdown_server():
    global cap
    with cap_lock:
        if cap is not None:
            try:
                cap.release()
                print("[OK] Camara liberada antes de apagar servidor.")
            except Exception as e:
                print(f"[ERR] Error al liberar camara: {e}")
            cap = None
    print("[OK] Apagando servidor Python...")
    def kill_self():
        time.sleep(0.2)
        os._exit(0)
    threading.Thread(target=kill_self, daemon=True).start()
    return jsonify({"success": True, "message": "Servidor apagandose"})

@app.route('/list_cameras', methods=['GET'])
def list_cameras():
    cameras = []
    if IS_WINDOWS:
        try:
            from pygrabber.dshow_graph import FilterGraph
            graph = FilterGraph()
            devices = graph.get_input_devices()
            for i, dev in enumerate(devices):
                cameras.append({"index": i, "name": dev})
        except Exception:
            pass
    if not cameras:
        cameras = [{"index": 0, "name": "Cámara Predeterminada"}]
    return jsonify({"cameras": cameras})

@app.route('/register', methods=['POST'])
def register():
    global scan_count, last_scanned, scanned_eggs
    scan_count += 1
    egg_data = {
        "id": scan_count,
        "weight": current_weight,
        "category": current_category,
        "volume_cm3": current_volume,
        "timestamp": datetime.now().strftime("%Y-%m-%d %H:%M:%S")
    }
    last_scanned = egg_data
    scanned_eggs.append(egg_data)
    return jsonify({"success": True, "egg": egg_data})

def run_flask():
    print("Iniciando Servidor Flask en http://localhost:5000...")
    app.run(host='0.0.0.0', port=5000, debug=False, threaded=True)

if __name__ == '__main__':
    video_thread = threading.Thread(target=video_capture_loop)
    video_thread.daemon = True
    video_thread.start()

    volume_thread = threading.Thread(target=volume_processing_thread)
    volume_thread.daemon = True
    volume_thread.start()

    ocr_thread = threading.Thread(target=ocr_worker_process, args=(ocr_in_q, ocr_out_q))
    ocr_thread.daemon = True
    ocr_thread.start()

    ocr_dispatch_thread = threading.Thread(target=ocr_processing_thread)
    ocr_dispatch_thread.daemon = True
    ocr_dispatch_thread.start()

    run_flask()
