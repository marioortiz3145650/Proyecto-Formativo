import sys
import os
import cv2
import numpy as np
from datetime import datetime

sys.path.append(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
from vision.egg_detector import EggDetector
from tools.egg_detector_backup_working import EggDetectorOld

def main():
    print("Iniciando COMPARADOR DE HUEVOS...")
    
    new_detector = EggDetector()
    old_detector = EggDetectorOld()
    
    cap = cv2.VideoCapture(0)
    if not cap.isOpened():
        print("Error: No se pudo abrir la cámara.")
        return
        
    os.makedirs("diagnostics", exist_ok=True)
    
    while True:
        ret, frame = cap.read()
        if not ret: break
        
        orig_img = frame.copy()
        
        ez_x, ez_y, ez_w, ez_h = 160, 20, 350, 220
        h_f, w_f = frame.shape[:2]
        ez_w = min(w_f - ez_x, ez_w)
        ez_h = min(h_f - ez_y, ez_h)
        
        egg_roi = frame[ez_y:ez_y+ez_h, ez_x:ez_x+ez_w]
        if egg_roi.size == 0: continue
        
        # Correr ambos detectores
        found_old, cnt_old, mask_old, _, _ = old_detector.detect(egg_roi.copy())
        found_new, cnt_new, mask_new, _, ellipse_new = new_detector.detect(egg_roi.copy())
        
        # Preparar visualización
        def draw_res(img, mask, cnt, name, color, diag_data=None):
            disp = img.copy()
            if mask is not None:
                mask_bgr = cv2.cvtColor(mask, cv2.COLOR_GRAY2BGR)
                disp = cv2.addWeighted(disp, 0.7, mask_bgr, 0.3, 0)
            
            if diag_data:
                for r in diag_data.get('rejected', []):
                    cv2.drawContours(disp, [r], -1, (0,0,255), 1)
                for c in diag_data.get('candidates', []):
                    cv2.drawContours(disp, [c], -1, (255,0,0), 2)
            
            if cnt is not None:
                cv2.drawContours(disp, [cnt], -1, color, 3)
                
            cv2.putText(disp, name, (10, 25), cv2.FONT_HERSHEY_SIMPLEX, 0.7, (255,255,255), 2)
            return disp
            
        img_old = draw_res(egg_roi, mask_old, cnt_old, "A) Detector Anterior (HSV)", (0,255,255))
        img_new = draw_res(egg_roi, mask_new, cnt_new, "B) Detector Nuevo (Jerarquia)", (0,255,0), getattr(new_detector, 'diagnostic_data', None))
        
        # C) Contorno final propuesto
        img_final = egg_roi.copy()
        if found_new and ellipse_new:
            try: cv2.ellipse(img_final, ellipse_new, (255,0,255), 2)
            except: pass
        cv2.putText(img_final, "C) Elipse/Caja Final", (10, 25), cv2.FONT_HERSHEY_SIMPLEX, 0.7, (255,255,255), 2)
        
        # Combinar las 3 imagenes
        def resize_h(img, t_h):
            if img.size == 0: return np.zeros((t_h, 300, 3), dtype=np.uint8)
            return cv2.resize(img, (int(img.shape[1] * (t_h / img.shape[0])), t_h))
            
        i1 = resize_h(img_old, 300)
        i2 = resize_h(img_new, 300)
        i3 = resize_h(img_final, 300)
        
        grid = np.hstack([i1, i2, i3])
        
        cv2.imshow("COMPARADOR DE HUEVOS (S: guardar, Q: salir)", grid)
        
        key = cv2.waitKey(30) & 0xFF
        if key == ord('q'): break
        elif key == ord('s'):
            ts = datetime.now().strftime("%H%M%S")
            cv2.imwrite(f"diagnostics/comparacion_huevos_{ts}.jpg", grid)
            print("Captura de diagnostico comparativo guardada.")
            
    cap.release()
    cv2.destroyAllWindows()

if __name__ == "__main__":
    main()
