import sys
import os
import cv2
import time
import numpy as np
import base64
import torch
import json
from datetime import datetime

# Import modules from main app
sys.path.append(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
from scale.weight_reader import WeightReader
from scale.display_detector import DisplayDetector
from calibration.calibration_manager import CalibrationManager
from config.system_config import SystemConfig

def main():
    print("Iniciando MODO DIAGNÓSTICO BÁSCULA...")
    
    # Initialize components
    config = SystemConfig()
    calib_mgr = CalibrationManager(config)
    display_detector = DisplayDetector(calib_mgr)
    weight_reader = WeightReader(calib_mgr, display_detector)
    
    cap = cv2.VideoCapture(0)
    if not cap.isOpened():
        print("Error: No se pudo abrir la cámara.")
        return
        
    cv2.namedWindow("DIAGNOSTICO BASCULA", cv2.WINDOW_NORMAL)
    cv2.resizeWindow("DIAGNOSTICO BASCULA", 800, 600)
    
    print("Presione 's' para forzar guardado, 'q' para salir.")
    
    os.makedirs("diagnostics", exist_ok=True)
    
    saved_cases = {"correct": False, "incorrect": False, "zero": False, "missing": False}
    
    while True:
        ret, frame = cap.read()
        if not ret:
            break
            
        raw_w, raw_conf, status_msg, proc_details = weight_reader.read_weight(frame)
        
        # Build composite dashboard
        roi_orig = proc_details.get("roi", np.zeros((100, 200, 3), dtype=np.uint8))
        if roi_orig is None or roi_orig.size == 0:
            roi_orig = np.zeros((100, 200, 3), dtype=np.uint8)
            
        roi_enh = proc_details.get("enhanced_roi", np.zeros_like(roi_orig))
        if roi_enh is None: roi_enh = np.zeros_like(roi_orig)
        
        roi_thresh = proc_details.get("thresh", np.zeros_like(roi_orig[:,:,0]))
        if roi_thresh is None: roi_thresh = np.zeros_like(roi_orig[:,:,0])
        roi_thresh_color = cv2.cvtColor(roi_thresh, cv2.COLOR_GRAY2BGR)
        
        # Draw predictions
        pred_img = roi_enh.copy()
        if pred_img.shape[:2] != (0,0):
            for ((bx, by, bw, bh), pred, conf) in proc_details.get("predictions", []):
                color = (0, 255, 0) if conf >= 65.0 else (0, 0, 255)
                cv2.rectangle(pred_img, (bx, by), (bx+bw, by+bh), color, 2)
                cv2.putText(pred_img, f"{pred}({conf:.0f}%)", (bx, by - 5), cv2.FONT_HERSHEY_SIMPLEX, 0.4, color, 1)
        
        # Resize all to same height
        h = max(100, roi_orig.shape[0])
        def resize_to_h(img, target_h):
            if img.size == 0: return np.zeros((target_h, 200, 3), dtype=np.uint8)
            ratio = target_h / img.shape[0]
            return cv2.resize(img, (int(img.shape[1]*ratio), target_h))
            
        i1 = resize_to_h(roi_orig, h)
        i2 = resize_to_h(roi_enh, h)
        i3 = resize_to_h(roi_thresh_color, h)
        i4 = resize_to_h(pred_img, h)
        
        # Stack horizontally
        top_row = np.hstack([i1, i2])
        bottom_row = np.hstack([i3, i4])
        
        # Ensure same width for rows
        max_w = max(top_row.shape[1], bottom_row.shape[1])
        top_row = cv2.copyMakeBorder(top_row, 0, 0, 0, max_w - top_row.shape[1], cv2.BORDER_CONSTANT)
        bottom_row = cv2.copyMakeBorder(bottom_row, 0, 0, 0, max_w - bottom_row.shape[1], cv2.BORDER_CONSTANT)
        
        grid = np.vstack([top_row, bottom_row])
        
        # Add info panel at bottom
        info_panel = np.zeros((100, grid.shape[1], 3), dtype=np.uint8)
        cv2.putText(info_panel, f"1. Orig | 2. Preproc | 3. Segm | 4. Cajas", (10, 20), cv2.FONT_HERSHEY_SIMPLEX, 0.5, (255,255,255), 1)
        
        peso_str = f"{raw_w} g" if raw_w >= 0 else "-- g"
        msg_str = status_msg if raw_w < 0 else "OK"
        if raw_w < 0 and "SIN D" in status_msg: msg_str = "SIN DIGITOS"
        
        cv2.putText(info_panel, f"Peso Final: {peso_str} | Confianza: {raw_conf:.1f}% | Estado: {msg_str}", (10, 50), cv2.FONT_HERSHEY_SIMPLEX, 0.6, (0,255,255), 2)
        
        dashboard = np.vstack([grid, info_panel])
        cv2.imshow("DIAGNOSTICO BASCULA", dashboard)
        
        # Auto save logic
        ts = datetime.now().strftime("%H%M%S")
        if raw_w > 0 and raw_conf > 90 and not saved_cases["correct"]:
            cv2.imwrite(f"diagnostics/bascula_correcta_{ts}.jpg", dashboard)
            saved_cases["correct"] = True
            print("Guardado caso correcto.")
        elif raw_w > 0 and raw_conf < 70 and not saved_cases["incorrect"]:
            cv2.imwrite(f"diagnostics/bascula_baja_conf_{ts}.jpg", dashboard)
            saved_cases["incorrect"] = True
            print("Guardado caso incorrecto/baja confianza.")
        elif raw_w == 0.0 and not saved_cases["zero"]:
            cv2.imwrite(f"diagnostics/bascula_cero_{ts}.jpg", dashboard)
            saved_cases["zero"] = True
            print("Guardado caso cero.")
        elif raw_w < 0 and not saved_cases["missing"]:
            cv2.imwrite(f"diagnostics/bascula_sindigitos_{ts}.jpg", dashboard)
            saved_cases["missing"] = True
            print("Guardado caso sin digitos.")
            
        key = cv2.waitKey(30) & 0xFF
        if key == ord('q'):
            break
        elif key == ord('s'):
            cv2.imwrite(f"diagnostics/bascula_manual_{ts}.jpg", dashboard)
            print("Guardado manual.")
            
    cap.release()
    cv2.destroyAllWindows()

if __name__ == "__main__":
    main()
