import cv2
import numpy as np

class EggDetectorOld:
    def __init__(self, brightness=0, contrast=1.0, min_area=300, max_area=100000):
        self.brightness = brightness
        self.contrast = contrast
        self.min_area = min_area
        self.max_area = max_area

    def adjust_illumination(self, frame):
        if self.contrast != 1.0 or self.brightness != 0:
            frame = cv2.convertScaleAbs(frame, alpha=self.contrast, beta=self.brightness)
        return frame

    def detect(self, frame_zone, egg_zone_box=None):
        if frame_zone is None or frame_zone.size == 0:
            return False, None, None, None, None

        h, w = frame_zone.shape[:2]

        adjusted = self.adjust_illumination(frame_zone)
        denoised = cv2.medianBlur(adjusted, 5)

        # Antigua detección por HSV
        hsv = cv2.cvtColor(denoised, cv2.COLOR_BGR2HSV)
        lower_color = np.array([5, 40, 40])
        upper_color = np.array([40, 255, 255])
        mask = cv2.inRange(hsv, lower_color, upper_color)

        kernel = cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (9, 9))
        mask_closed = cv2.morphologyEx(mask, cv2.MORPH_CLOSE, kernel, iterations=2)
        mask_opened = cv2.morphologyEx(mask_closed, cv2.MORPH_OPEN, kernel, iterations=1)

        contours, _ = cv2.findContours(mask_opened, cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_SIMPLE)
        if not contours:
            return False, None, mask_opened, None, None

        area_max_limit = float(w * h) * 0.88
        valid_cnts = []

        for c in contours:
            area = cv2.contourArea(c)
            if area < self.min_area or area > min(self.max_area, area_max_limit):
                continue
                
            rect = cv2.minAreaRect(c)
            hull = cv2.convexHull(c)
            valid_cnts.append((c, area, hull, rect))

        if not valid_cnts:
            return False, None, mask_opened, None, None

        best_cnt, best_area, best_hull, best_rect = max(valid_cnts, key=lambda item: item[1])

        ellipse = None
        if len(best_hull) >= 5:
            try: ellipse = cv2.fitEllipse(best_hull)
            except: ellipse = best_rect
        else:
            ellipse = best_rect

        return True, best_cnt, mask_opened, best_hull, ellipse
