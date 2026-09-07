import os
import json
import cv2
import numpy as np
import torch
import torch.nn as nn
from PIL import Image

try:
    from scale.display_detector import DisplayDetector
except ImportError:
    DisplayDetector = None


class DigitCNN(nn.Module):
    """
    Red Neuronal Convolucional (CNN) en PyTorch para clasificación de dígitos de báscula (7 segmentos).
    Arquitectura idéntica a la entrenada en Modelo-peso:
    - Entrada: 1x32x32 (escala de grises)
    - 2 bloques Conv2D (16 y 32 filtros) con BatchNorm, ReLU y MaxPool
    - Clasificador con Dropout(0.4) y capa lineal para 11 clases: ['0'-'9', 'blank']
    """
    def __init__(self, num_classes=11):
        super(DigitCNN, self).__init__()
        self.features = nn.Sequential(
            nn.Conv2d(1, 16, 3, padding=1),
            nn.BatchNorm2d(16),
            nn.ReLU(),
            nn.MaxPool2d(2),

            nn.Conv2d(16, 32, 3, padding=1),
            nn.BatchNorm2d(32),
            nn.ReLU(),
            nn.MaxPool2d(2),
        )
        self.classifier = nn.Sequential(
            nn.Flatten(),
            nn.Linear(32 * 8 * 8, 64),
            nn.ReLU(),
            nn.Dropout(0.4),
            nn.Linear(64, num_classes),
        )

    def forward(self, x):
        x = self.features(x)
        x = self.classifier(x)
        return x


def preprocesar(gray_crop):
    """
    Preprocesamiento idéntico al utilizado durante el entrenamiento del modelo de peso:
    1. Neutraliza el margen superior derecho (elimina marcas fijas como puntos o iconos)
    2. Ecualización adaptativa CLAHE (tileGridSize=4x4, clipLimit=1.0)
    3. Suavizado Gaussiano (5x5)
    4. Umbralización adaptativa invertida (THRESH_BINARY_INV, block_size=21, C=10)
    5. Filtrado de ruido por componentes conectados (elimina áreas < 12 px)
    6. Cierre morfológico con kernel 2x2
    Preprocesamiento adaptativo para los dígitos de la báscula:
    1. Si el recorte tiene margen amplio (w >= 28), neutraliza el margen superior derecho (ícono/punto).
    2. Ecualización adaptativa CLAHE (tileGridSize=4x4, clipLimit=1.0).
    3. Suavizado Gaussiano suave.
    4. Umbralización adaptativa invertida (THRESH_BINARY_INV).
    5. Filtrado de ruido por componentes conectados adaptativo al tamaño (no borra trazos finos del 4).
    6. Cierre morfológico con kernel 2x2.
    """
    if gray_crop is None or gray_crop.size == 0:
        return gray_crop

    h, w = gray_crop.shape[:2]
    margen = max(1, int(w * 0.10))
    gray_crop = gray_crop.copy()
    gray_crop[0:max(1, int(h * 0.15)), w - margen:w] = int(np.median(gray_crop))

    # Solo neutralizar la esquina superior derecha si el slot tiene suficiente margen
    # Si el recuadro es estrecho (w < 28), la esquina es parte del dígito (ej: el 4 o 7)
    if w >= 28 and h >= 35:
        margen = max(1, int(w * 0.10))
        gray_crop[0:max(1, int(h * 0.15)), w - margen:w] = int(np.median(gray_crop))

    clahe = cv2.createCLAHE(clipLimit=1.0, tileGridSize=(4, 4))
    eq = clahe.apply(gray_crop)
    blur = cv2.GaussianBlur(eq, (5, 5), 0)
    k_size = (3, 3) if min(h, w) < 25 else (5, 5)
    blur = cv2.GaussianBlur(eq, k_size, 0)
    th = cv2.adaptiveThreshold(
        blur, 255,
        cv2.ADAPTIVE_THRESH_GAUSSIAN_C,
        cv2.THRESH_BINARY_INV,
        21, 10
    )

    num_labels, labels, stats, _ = cv2.connectedComponentsWithStats(th, connectivity=8)
    limpio = np.zeros_like(th)
    area_minima = 12
    # Área mínima adaptativa: en recortes pequeños, trazos de 4/7 no se eliminan como ruido
    area_minima = max(2, min(12, int(h * w * 0.005)))
    for i in range(1, num_labels):
        area = stats[i, cv2.CC_STAT_AREA]
        if area >= area_minima:
            limpio[labels == i] = 255

    kernel = np.ones((2, 2), np.uint8)
    limpio = cv2.morphologyEx(limpio, cv2.MORPH_CLOSE, kernel)
    return limpio


def find_digit_split(gray_roi, default_slots=2):
    """
    Encuentra el punto de división óptimo entre los dos dígitos (valle o espacio vacío)
    en lugar de forzar un corte ciego en w // 2. Esto evita cortar trazos del dígito 4 o 5.
    """
    h, w = gray_roi.shape[:2]
    if w < 16:
        return [0, w // 2, w]

    try:
        clahe = cv2.createCLAHE(clipLimit=1.0, tileGridSize=(4, 4))
        eq = clahe.apply(gray_roi)
        blur = cv2.GaussianBlur(eq, (3, 3), 0)
        th = cv2.adaptiveThreshold(blur, 255, cv2.ADAPTIVE_THRESH_GAUSSIAN_C, cv2.THRESH_BINARY_INV, 21, 10)

        # Histograma de columnas (suma de píxeles activos)
        col_hist = np.sum(th, axis=0) / 255.0

        # Buscar el punto más bajo (valle) en la zona central (entre 35% y 65% del ancho)
        search_start = int(w * 0.35)
        search_end = int(w * 0.65)
        if search_end > search_start + 1:
            window = 3
            smoothed = np.convolve(col_hist[search_start:search_end], np.ones(window)/window, mode='same')
            valley_idx = search_start + int(np.argmin(smoothed))
            return [0, valley_idx, w]
    except Exception:
        pass

    return [0, w // 2, w]


class WeightReader:
    """
    Lector de peso para básculas digitales mediante segmentación por slots fijos y PyTorch DigitCNN.
    Lector de peso para básculas digitales mediante segmentación por slots adaptativos y PyTorch DigitCNN.
    Carga el modelo 'digit_model.pth' y 'labels.json' entrenados específicamente para la báscula.
    """
    def __init__(self, display_detector=None, digit_recognizer=None, slots=2, img_size=32):
        if display_detector is None and DisplayDetector is not None:
            self.display_detector = DisplayDetector()
        else:
            self.display_detector = display_detector

        self.slots = slots
        self.img_size = img_size
        self.classes = ['0', '1', '2', '3', '4', '5', '6', '7', '8', '9', 'blank']
        self.device = torch.device("cuda" if torch.cuda.is_available() else "cpu")
        self.model = None
        self.is_available = False
        self._load_model()

    def _load_model(self):
        try:
            base_dir = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
            model_path = os.path.join(base_dir, "models", "digit_model.pth")
            labels_path = os.path.join(base_dir, "models", "labels.json")

            if not os.path.exists(model_path):
                print(f"[WeightReader] Modelo no encontrado en {model_path}")
                self.is_available = False
                return

            if os.path.exists(labels_path):
                with open(labels_path, 'r', encoding='utf-8') as f:
                    self.classes = json.load(f)

            self.model = DigitCNN(num_classes=len(self.classes)).to(self.device)
            state_dict = torch.load(model_path, map_location=self.device)
            self.model.load_state_dict(state_dict)
            self.model.eval()
            self.is_available = True
            print(f"[WeightReader] Modelo PyTorch DigitCNN cargado exitosamente. Clases: {self.classes}")
        except Exception as e:
            print(f"[WeightReader] Error al cargar modelo de peso: {e}")
            self.model = None
            self.is_available = False

    def predict_slot(self, slot_gray):
        """
        Recibe un recorte en escala de grises de una posición de dígito y retorna (clase, confianza_porcentaje)
        """
        if self.model is None or slot_gray is None or slot_gray.size == 0:
            return "blank", 0.0

        proc = preprocesar(slot_gray)
        pil_img = Image.fromarray(proc).resize((self.img_size, self.img_size))
        tensor = torch.from_numpy(np.array(pil_img)).float() / 255.0
        tensor = tensor.unsqueeze(0).unsqueeze(0).to(self.device)  # (1, 1, 32, 32)

        with torch.no_grad():
            output = self.model(tensor)
            probs = torch.softmax(output, dim=1)
            conf, pred_idx = torch.max(probs, 1)

        idx = pred_idx.item()
        label = self.classes[idx] if idx < len(self.classes) else "blank"
        conf_pct = float(conf.item()) * 100.0
        return label, conf_pct

    def read_weight(self, frame):
        """
        Lee el peso del frame de la cámara.
        Retorna: (weight: float, confidence: float, status_msg: str, proc_details: dict)
        """
        proc_details = {
            "final_boxes": [],
            "slot_predictions": [],
            "raw_str": "",
            "roi": None,
            "enhanced_roi": None
        }

        if not self.is_available or self.model is None:
            return -1.0, 0.0, "Modelo de peso no disponible", proc_details

        if self.display_detector is None:
            return -1.0, 0.0, "Sin detector de pantalla configurado", proc_details

        roi = self.display_detector.crop_display(frame)
        if roi is None or roi.size == 0:
            return -1.0, 0.0, "Sin región de pantalla", proc_details

        h_roi, w_roi = roi.shape[:2]
        gray = cv2.cvtColor(roi, cv2.COLOR_BGR2GRAY) if len(roi.shape) == 3 else roi.copy()

        proc_details["roi"] = roi
        proc_details["enhanced_roi"] = roi

        slot_w = w_roi // self.slots
        # Encuentra división adaptativa entre dígitos (valle)
        splits = find_digit_split(gray, default_slots=self.slots)

        digitos = []
        confidences = []
        final_boxes = []

        for i in range(self.slots):
            sx = i * slot_w
            ex = w_roi if i == self.slots - 1 else (i + 1) * slot_w
        for i in range(len(splits) - 1):
            sx = splits[i]
            ex = splits[i + 1]
            slot_gray = gray[:, sx:ex]
            

            box = (sx, 0, ex - sx, h_roi)
            final_boxes.append(box)

            label, conf = self.predict_slot(slot_gray)
            proc_details["slot_predictions"].append({
                "slot": i,
                "box": box,
                "label": label,
                "confidence": conf
            })

            if label != "blank":
                digitos.append(label)
                confidences.append(conf)

        proc_details["final_boxes"] = final_boxes

        raw = "".join(digitos)
        proc_details["raw_str"] = raw
        avg_conf = sum(confidences) / len(confidences) if confidences else 0.0

        if not raw:
            # Ambos slots están en blanco -> pantalla apagada o báscula en cero
            return 0.0, avg_conf, "0g", proc_details

        if raw.isdigit():
            val = float(raw)
            if val == 0.0:
                return 0.0, avg_conf, "0g", proc_details
            elif 10.0 <= val <= 150.0:
                return val, avg_conf, "OK", proc_details
            else:
                return val, avg_conf, "Lectura fuera de rango", proc_details

        return -1.0, avg_conf, "Lectura no numérica", proc_details
