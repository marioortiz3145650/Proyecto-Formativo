import cv2
import numpy as np

class EggDetector:
    """
    PARTE 2 — DETECCIÓN DEL HUEVO
    Segmentación robusta con corrección de iluminación, filtrado por morfología,
    área, relación de aspecto, posición y circularidad/solidez.
    """
    def __init__(self, brightness=0, contrast=1.0, min_area=300, max_area=100000):
        self.brightness = brightness
        self.contrast = contrast
        self.min_area = min_area
        self.max_area = max_area

    def adjust_illumination(self, frame):
        """Aplica ajustes de brillo, contraste y ecualización adaptativa CLAHE."""
        if self.contrast != 1.0 or self.brightness != 0:
            frame = cv2.convertScaleAbs(frame, alpha=self.contrast, beta=self.brightness)
        return frame

    def detect(self, frame_zone, egg_zone_box=None):
        if frame_zone is None or frame_zone.size == 0:
            return False, None, None, None, None

        h, w = frame_zone.shape[:2]
        if h < 10 or w < 10:
            return False, None, None, None, None

        # 1. Preprocesamiento (Código anterior recuperado)
        denoised = cv2.medianBlur(frame_zone, 5)
        gray_denoised = cv2.cvtColor(denoised, cv2.COLOR_BGR2GRAY)

        # 2. Máscara de fondo (6 pixeles del borde)
        border_mask = np.ones((h, w), dtype=bool)
        border_mask[6:-6, 6:-6] = False

        lab = cv2.cvtColor(denoised, cv2.COLOR_BGR2LAB).astype(np.float32)
        L, A, B = lab[:,:,0], lab[:,:,1], lab[:,:,2]
        
        bg_a_mean = np.mean(A[border_mask])
        bg_b_mean = np.mean(B[border_mask])

        # Distancia cromática (canales A y B de LAB): ignora brillo L (sombras)
        chroma_dist = np.sqrt((A - bg_a_mean)**2 + (B - bg_b_mean)**2)
        dist_norm = cv2.normalize(chroma_dist, None, 0, 255, cv2.NORM_MINMAX).astype(np.uint8)
        _, mask_col = cv2.threshold(dist_norm, 0, 255, cv2.THRESH_BINARY + cv2.THRESH_OTSU)

        candidate_masks = [mask_col]

        # Máscara de intensidad Otsu
        blur_gray = cv2.GaussianBlur(gray_denoised, (5, 5), 0)
        bg_gray_mean = np.mean(gray_denoised[border_mask])
        is_light_bg = bg_gray_mean > 110

        if is_light_bg:
            _, mask_gray_inv = cv2.threshold(blur_gray, 0, 255, cv2.THRESH_BINARY_INV + cv2.THRESH_OTSU)
            candidate_masks.append(mask_gray_inv)
        else:
            _, mask_gray_norm = cv2.threshold(blur_gray, 0, 255, cv2.THRESH_BINARY + cv2.THRESH_OTSU)
            candidate_masks.append(mask_gray_norm)

        self.diagnostic_data = {'candidates': [], 'rejected': [], 'best': None}
        
        best_candidate = None
        best_score = -1.0
        best_mask = None
        
        kernel_close = np.ones((5, 5), np.uint8)
        kernel_open = np.ones((5, 5), np.uint8)

        # 3. Evaluación de contornos
        if not hasattr(self, 'ellipse_history'):
            from collections import deque
            self.ellipse_history = deque(maxlen=5)
            self.last_stable_cx = None
            self.last_stable_cy = None
            self.unstable_frames = 0
            self.last_stable_frame_count = 0

        for mask in candidate_masks:
            cleaned = cv2.morphologyEx(mask, cv2.MORPH_CLOSE, kernel_close)
            cleaned = cv2.morphologyEx(cleaned, cv2.MORPH_OPEN, kernel_open)

            # REQUERIMIENTO: RETR_EXTERNAL para contorno exterior y unir interrupciones pequeñas
            contours, hierarchy = cv2.findContours(cleaned, cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_SIMPLE)
            if not contours:
                continue

            for c in contours:
                area = cv2.contourArea(c)
                # Permitimos un área mínima pequeña (800) para cuando la cámara está muy alta
                if area < 800 or area > (w * h * 0.88):
                    self.diagnostic_data['rejected'].append(c)
                    continue

                x_b, y_b, w_b, h_b = cv2.boundingRect(c)
                margin = 3
                if x_b <= margin or y_b <= margin or (x_b + w_b) >= (w - margin) or (y_b + h_b) >= (h - margin):
                    self.diagnostic_data['rejected'].append(c)
                    continue

                if len(c) < 5:
                    self.diagnostic_data['rejected'].append(c)
                    continue

                hull = cv2.convexHull(c)
                hull_area = cv2.contourArea(hull)
                if hull_area <= 0:
                    continue
                
                # Solidez: Un óvalo no tiene huecos o puntas fuertes.
                solidity = area / hull_area
                if solidity < 0.88:
                    self.diagnostic_data['rejected'].append(c)
                    continue
                    
                # Extensión: Relación entre área y bounding box. Rechaza formas "L" o muy irregulares.
                extent = area / float(w_b * h_b)
                if extent < 0.65 or extent > 0.89:
                    self.diagnostic_data['rejected'].append(c)
                    continue

                try: ellipse_candidate = cv2.fitEllipseDirect(c)
                except Exception: ellipse_candidate = cv2.fitEllipse(c)

                (ecx, ecy), (minor_ax, major_ax), angle = ellipse_candidate
                if minor_ax <= 0:
                    continue
                aspect = major_ax / minor_ax
                # Relación de aspecto típica de un huevo
                if aspect < 1.10 or aspect > 1.80:
                    self.diagnostic_data['rejected'].append(c)
                    continue

                # Relación de área respecto a una elipse perfecta.
                ellipse_area = (np.pi / 4.0) * major_ax * minor_ax
                ellipse_ratio = area / ellipse_area if ellipse_area > 0 else 0
                if ellipse_ratio < 0.80 or ellipse_ratio > 1.20:
                    self.diagnostic_data['rejected'].append(c)
                    continue

                # REQUERIMIENTO: Filtro de Color estricto (solo cafe naranjoso / cafe clarito)
                c_mask = np.zeros((h, w), dtype=np.uint8)
                cv2.drawContours(c_mask, [c], -1, 255, -1)
                mean_hsv = cv2.mean(cv2.cvtColor(frame_zone, cv2.COLOR_BGR2HSV), mask=c_mask)
                hue, sat, _ = mean_hsv[0], mean_hsv[1], mean_hsv[2]
                
                # OpenCV Hue: 0-180. Naranja/Café suele estar entre 5 y 35. 
                # Descartamos rojos puros (<2), amarillos verdosos (>45) y grises/blancos (sat < 15)
                if hue < 2 or hue > 45 or sat < 15:
                    self.diagnostic_data['rejected'].append(c)
                    continue

                self.diagnostic_data['candidates'].append(c)
                
                # REQUERIMIENTO: Seguimiento Temporal - Distancia al centro anterior
                distance_modifier = 1.0
                if self.last_stable_cx is not None and self.last_stable_cy is not None:
                    dist = np.sqrt((ecx - self.last_stable_cx)**2 + (ecy - self.last_stable_cy)**2)
                    if dist < 20: distance_modifier = 1.3  # Boost fuerte por continuidad perfecta
                    elif dist < 50: distance_modifier = 1.1 # Boost ligero
                    elif dist > 150: distance_modifier = 0.4 # Penalización fuerte por salto lejos
                    elif dist > 80: distance_modifier = 0.7 # Penalización ligera

                score = area * (solidity ** 2) * (1.0 - min(0.5, abs(1.0 - ellipse_ratio))) * distance_modifier
                
                if score > best_score:
                    best_score = score
                    best_candidate = (c, area, hull, ellipse_candidate, cv2.minAreaRect(c))
                    best_mask = cleaned

        # Tolerancia a frames malos (aprox 25 frames = 0.8s)
        if best_candidate is None:
            if self.last_stable_frame_count > 0:
                self.last_stable_frame_count -= 1
                return True, self.last_stable_cnt, mask_col, self.last_stable_hull, self.last_stable_ellipse
            
            # Si se acaba la tolerancia, limpiar historia
            self.ellipse_history.clear()
            self.last_stable_cx = None
            self.last_stable_cy = None
            return False, None, mask_col, None, None

        best_cnt, new_area, best_hull, best_ellipse, best_rect = best_candidate
        
        # REQUERIMIENTO: Suavizado con historial corto (Media Móvil)
        self.ellipse_history.append(best_ellipse)
        
        avg_cx, avg_cy, avg_minor, avg_major, avg_angle = 0, 0, 0, 0, 0
        n = len(self.ellipse_history)
        for (cx, cy), (minor, major), ang in self.ellipse_history:
            avg_cx += cx
            avg_cy += cy
            avg_minor += minor
            avg_major += major
            avg_angle += ang
            
        smoothed_ellipse = (
            (avg_cx / n, avg_cy / n), 
            (avg_minor / n, avg_major / n), 
            avg_angle / n
        )
        
        # Actualizamos tracking inmediatamente
        self.last_stable_cx, self.last_stable_cy = smoothed_ellipse[0]
        self.last_stable_ellipse = smoothed_ellipse
        self.last_stable_cnt = best_cnt
        self.last_stable_hull = best_hull
        self.last_stable_frame_count = 25 # Tolerancia al máximo
        
        self.diagnostic_data['best'] = best_cnt

        return True, best_cnt, best_mask, best_hull, smoothed_ellipse

    def draw_detection_overlay(self, frame, contour, ellipse_or_rect, offset_x=0, offset_y=0):
        """Dibuja EXCLUSIVAMENTE una forma ovalada perfecta (elipse geométrica) en morado."""
        if frame is None:
            return frame

        annotated = frame.copy()
        
        # Dibujar UNICAMENTE el óvalo perfecto
        if ellipse_or_rect is not None:
            try:
                (cx, cy), (d1, d2), angle = ellipse_or_rect
                global_ellipse = ((cx + offset_x, cy + offset_y), (d1, d2), angle)
                # Forma ovalada perfecta en MORADO, grosor 3 para que se vea claro
                cv2.ellipse(annotated, global_ellipse, (255, 0, 255), 3)
            except Exception:
                pass

        return annotated
