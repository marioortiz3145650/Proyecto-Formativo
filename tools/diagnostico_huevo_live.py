import sys
import os
import cv2
import time
import numpy as np
from datetime import datetime

# Import modules from main app
sys.path.append(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
from vision.egg_detector import EggDetector
from vision.egg_measurement import EggMeasurement
from vision.volume_calculator import VolumeCalculator
from calibration.calibration_manager import CalibrationManager
from config.system_config import SystemConfig

def main():
    print("Iniciando MODO DIAGNÓSTICO HUEVO...")
    
    config = SystemConfig()
    calib_mgr = CalibrationManager(config)
    egg_detector = EggDetector()
    egg_measurer = EggMeasurement(calib_mgr)
    vol_calc = VolumeCalculator()
    
    cap = cv2.VideoCapture(0)
    if not cap.isOpened():
        print("Error: No se pudo abrir la cámara.")
        return
        
    cv2.namedWindow("DIAGNOSTICO HUEVO", cv2.WINDOW_NORMAL)
    cv2.resizeWindow("DIAGNOSTICO HUEVO", 1000, 800)
    
    print("Presione 's' para forzar guardado, 'q' para salir.")
    os.makedirs("diagnostics", exist_ok=True)
    
    while True:
        ret, frame = cap.read()
        if not ret: break
        
        # 1. Imagen Original
        orig_img = frame.copy()
        
        # 2. ROI del Huevo
        ez_x, ez_y, ez_w, ez_h = 160, 20, 350, 220
        h_f, w_f = frame.shape[:2]
        ez_w = min(w_f - ez_x, ez_w)
        ez_h = min(h_f - ez_y, ez_h)
        
        egg_roi = frame[ez_y:ez_y+ez_h, ez_x:ez_x+ez_w]
        if egg_roi.size == 0: continue
        
        # We need to extract the intermediate steps from egg_detector
        # Since egg_detector doesn't return intermediate images natively, 
        # we will replicate the exact pipeline here to show it:
        adjusted = egg_detector.adjust_illumination(egg_roi)
        blur = cv2.bilateralFilter(adjusted, 9, 75, 75)
        gray = cv2.cvtColor(blur, cv2.COLOR_BGR2GRAY)
        clahe = cv2.createCLAHE(clipLimit=2.0, tileGridSize=(8,8))
        gray_eq = clahe.apply(gray)
        
        v = np.median(gray_eq)
        sigma = 0.33
        lower = int(max(0, (1.0 - sigma) * v))
        upper = int(min(255, (1.0 + sigma) * v))
        edged = cv2.Canny(gray_eq, lower, upper)
        
        # Run actual detector to get final mask and contour
        found, cnt, mask, hull, ellipse_or_rect = egg_detector.detect(egg_roi)
        
        # 3. Filtrada
        img_blur = blur
        # 4. Canny
        img_canny = cv2.cvtColor(edged, cv2.COLOR_GRAY2BGR)
        # 5. Mascara final
        img_mask = cv2.cvtColor(mask if mask is not None else np.zeros_like(edged), cv2.COLOR_GRAY2BGR)
        # 6. Contornos (Jerarquía y diagnósticos)
        img_cnt = egg_roi.copy()
        
        diag = getattr(egg_detector, 'diagnostic_data', {})
        rejected = diag.get('rejected', [])
        candidates = diag.get('candidates', [])
        best_cnt = diag.get('best', None)
        
        # Dibujar Rojos (rechazados)
        for r_cnt in rejected:
            cv2.drawContours(img_cnt, [r_cnt], -1, (0,0,255), 1)
            
        # Dibujar Azules (candidatos)
        for c_cnt in candidates:
            if best_cnt is None or not np.array_equal(c_cnt, best_cnt):
                cv2.drawContours(img_cnt, [c_cnt], -1, (255,0,0), 2)
                
        # Dibujar Verde (mejor seleccionado)
        if best_cnt is not None:
            cv2.drawContours(img_cnt, [best_cnt], -1, (0,255,0), 3)
            
        if found and ellipse_or_rect:
            try: cv2.ellipse(img_cnt, ellipse_or_rect, (255,0,255), 2)
            except: pass
                
        # Resize row 1 (Orig, ROI)
        r1 = np.hstack([cv2.resize(orig_img, (320, 240)), cv2.resize(egg_roi, (320, 240))])
        # Resize row 2 (Blur, Canny)
        r2 = np.hstack([cv2.resize(img_blur, (320, 240)), cv2.resize(img_canny, (320, 240))])
        # Resize row 3 (Mask, Cnt)
        r3 = np.hstack([cv2.resize(img_mask, (320, 240)), cv2.resize(img_cnt, (320, 240))])
        
        grid = np.vstack([r1, r2, r3])
        
        # Info panel
        info = np.zeros((150, grid.shape[1], 3), dtype=np.uint8)
        
        if found:
            meas = egg_measurer.measure(cnt, hull, ellipse_or_rect)
            if meas:
                pf = calib_mgr.config.get("parallax_factor", 1.0)
                px_cm = calib_mgr.pixels_per_cm
                vol_res = vol_calc.calculate_all(mask, cnt, meas["largo_cm"], meas["ancho_cm"], px_cm, pf)
                
                t1 = f"7. Px: L={meas['major_axis_px']:.1f} W={meas['minor_axis_px']:.1f}"
                t2 = f"8. Escala: {px_cm:.2f} px/cm"
                t3 = f"9. Cm: L={meas['largo_cm']:.2f} W={meas['ancho_cm']:.2f}"
                t4 = f"10. Parallax: {pf:.2f}"
                t5 = f"11. Vol Final: {vol_res['volumen_cm3']:.1f} cm3"
                
                cv2.putText(info, t1, (10, 30), cv2.FONT_HERSHEY_SIMPLEX, 0.6, (255,255,255), 1)
                cv2.putText(info, t2, (300, 30), cv2.FONT_HERSHEY_SIMPLEX, 0.6, (255,255,255), 1)
                cv2.putText(info, t3, (10, 60), cv2.FONT_HERSHEY_SIMPLEX, 0.6, (0,255,0), 2)
                cv2.putText(info, t4, (300, 60), cv2.FONT_HERSHEY_SIMPLEX, 0.6, (255,255,255), 1)
                cv2.putText(info, t5, (10, 100), cv2.FONT_HERSHEY_SIMPLEX, 0.8, (0,255,255), 2)
            else:
                cv2.putText(info, "CONTORNO INVALIDO", (10, 50), cv2.FONT_HERSHEY_SIMPLEX, 1.0, (0,0,255), 2)
        else:
            cv2.putText(info, "CONTORNO INVALIDO (No se detecto huevo)", (10, 50), cv2.FONT_HERSHEY_SIMPLEX, 1.0, (0,0,255), 2)
            
        dashboard = np.vstack([grid, info])
        cv2.imshow("DIAGNOSTICO HUEVO", dashboard)
        
        key = cv2.waitKey(30) & 0xFF
        if key == ord('q'): break
        elif key == ord('s'):
            ts = datetime.now().strftime("%H%M%S")
            cv2.imwrite(f"diagnostics/huevo_manual_{ts}.jpg", dashboard)
            print("Captura guardada.")
            
    cap.release()
    cv2.destroyAllWindows()

if __name__ == "__main__":
    main()
