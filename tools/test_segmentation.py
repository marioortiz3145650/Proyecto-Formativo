import os
import time
import json
import torch
import torch.nn as nn
import cv2
import numpy as np
from torchvision import transforms
from PIL import Image, ImageTk
import tkinter as tk
from tkinter import filedialog, messagebox

# ==========================================
# 1. MODELO CNN (Para cargar los pesos)
# ==========================================
class DigitCNN(nn.Module):
    def __init__(self):
        super(DigitCNN, self).__init__()
        self.features = nn.Sequential(
            nn.Conv2d(3, 32, kernel_size=3, padding=1),
            nn.BatchNorm2d(32),
            nn.ReLU(),
            nn.MaxPool2d(2),
            
            nn.Conv2d(32, 64, kernel_size=3, padding=1),
            nn.BatchNorm2d(64),
            nn.ReLU(),
            nn.MaxPool2d(2),
            
            nn.Conv2d(64, 128, kernel_size=3, padding=1),
            nn.BatchNorm2d(128),
            nn.ReLU(),
            nn.MaxPool2d(2),
        )
        self.classifier = nn.Sequential(
            nn.Dropout(0.5),
            nn.Linear(128 * 4 * 4, 256),
            nn.ReLU(),
            nn.Dropout(0.5),
            nn.Linear(256, 10)
        )
        
    def forward(self, x):
        x = self.features(x)
        x = x.view(x.size(0), -1)
        x = self.classifier(x)
        return x

def load_inference_model():
    model_path = "models/digit_model.pth"
    meta_path = "models/digit_model_meta.json"
    
    if not os.path.exists(model_path) or not os.path.exists(meta_path):
        print(f"Error: No se encontró el modelo en {model_path}")
        return None, None, None
        
    with open(meta_path, 'r') as f:
        meta = json.load(f)
        
    device = torch.device("cuda" if torch.cuda.is_available() else "cpu")
    model = DigitCNN().to(device)
    model.load_state_dict(torch.load(model_path, map_location=device))
    model.eval()
    
    return model, meta, device

# ==========================================
# 2. UI Y DEBUGGER AVANZADO DE SEGMENTACIÓN
# ==========================================
class SegmentationDebugger:
    def __init__(self, parent, img_path, model, transform, classes, device):
        self.top = tk.Toplevel(parent)
        self.top.title(f"DEBUG: {os.path.basename(img_path)}")
        self.top.configure(bg="#1e1e1e")
        self.top.state('zoomed') # Maximizar ventana para ver bien el debug
        
        self.model = model
        self.transform = transform
        self.classes = classes
        self.device = device
        self.filename = os.path.basename(img_path)
        
        self.cv_img = cv2.imread(img_path)
        if self.cv_img is None:
            return
            
        # Top Frame para los paneles
        self.frame_images = tk.Frame(self.top, bg="#1e1e1e")
        self.frame_images.pack(fill=tk.BOTH, expand=True, pady=10)
        
        self.canvas_main = tk.Canvas(self.frame_images, bg="#1e1e1e", highlightthickness=0)
        self.canvas_main.pack(fill=tk.BOTH, expand=True)
        
        # Bottom Frame para resultados
        self.frame_results = tk.Frame(self.top, bg="#2d2d2d", relief=tk.RAISED, borderwidth=2)
        self.frame_results.pack(fill=tk.X, side=tk.BOTTOM, ipady=10)
        
        self.lbl_result = tk.Label(self.frame_results, text="", font=("Arial", 28, "bold"), bg="#2d2d2d")
        self.lbl_result.pack(pady=5)
        
        self.lbl_stats = tk.Label(self.frame_results, text="", font=("Courier", 12), bg="#2d2d2d", fg="lightgray")
        self.lbl_stats.pack(pady=5)
        
        self.btn_next = tk.Button(self.frame_results, text="Siguiente Imagen (ENTER / ESPACIO)", command=self.top.destroy, bg="green", fg="white", font=("Arial", 14, "bold"))
        self.btn_next.pack(pady=10)
        
        self.top.bind("<Return>", lambda e: self.top.destroy())
        self.top.bind("<space>", lambda e: self.top.destroy())
        self.top.bind("<c>", lambda e: self.top.destroy())
        
        self.process_image()
        
        self.top.focus_force()
        self.top.wait_window(self.top)

    def draw_text(self, img, text, color=(0,255,255)):
        cv2.putText(img, text, (5, 25), cv2.FONT_HERSHEY_SIMPLEX, 0.7, (0,0,0), 3, cv2.LINE_AA)
        cv2.putText(img, text, (5, 25), cv2.FONT_HERSHEY_SIMPLEX, 0.7, color, 1, cv2.LINE_AA)
        return img

    def process_image(self):
        img = self.cv_img.copy()
        h_img, w_img = img.shape[:2]
        start_time_cv = time.perf_counter()
        
        # 1. Binarización
        # IMPORTANTE: No usar GaussianBlur aquí porque difumina los dígitos más débiles o delgados,
        # causando que el adaptiveThreshold los borre por completo (ej. el '3' en la imagen 000_screen).
        gray = cv2.cvtColor(img, cv2.COLOR_BGR2GRAY)
        thresh = cv2.adaptiveThreshold(gray, 255, cv2.ADAPTIVE_THRESH_GAUSSIAN_C, cv2.THRESH_BINARY_INV, 21, 10)
        
        img_thresh = cv2.cvtColor(thresh.copy(), cv2.COLOR_GRAY2BGR)
        
        # 2. Análisis de Contornos Crudos (Antes de Morfología)
        contours_raw, _ = cv2.findContours(thresh, cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_SIMPLE)
        img_raw_contours = img.copy()
        discarded_raw = []
        kept_raw = []
        
        for c in contours_raw:
            x, y, w, h = cv2.boundingRect(c)
            # CRÍTICO: El problema del '30' detectado como '311' ocurría porque el segmento horizontal
            # superior del '0' estaba siendo borrado por error, partiendo el '0' en dos.
            # SOLUCIÓN: Solo borraremos líneas horizontales si están en el 25% INFERIOR de la imagen (sombra).
            is_horizontal = w > h * 2.5
            is_near_bottom = y > h_img * 0.75
            
            if w > w_img * 0.4 or w < 3 or h < 3 or (is_horizontal and is_near_bottom):
                discarded_raw.append(c)
                cv2.drawContours(thresh, [c], -1, 0, -1) # Borrar de la máscara
            else:
                kept_raw.append(c)
                
        cv2.drawContours(img_raw_contours, discarded_raw, -1, (0, 0, 255), 1)
        cv2.drawContours(img_raw_contours, kept_raw, -1, (0, 255, 0), 1)
        
        # 3. Morfología (Para unir los segmentos verticales rotos)
        # Usamos un kernel (4, 8) que es excelente para unir saltos verticales (como en el '1')
        # pero suficientemente delgado para no tragar ruido horizontal vecino.
        kernel = cv2.getStructuringElement(cv2.MORPH_RECT, (4, 8))
        morph = cv2.morphologyEx(thresh, cv2.MORPH_CLOSE, kernel)
        img_morph = cv2.cvtColor(morph, cv2.COLOR_GRAY2BGR)
        
        # 4. Encontrar cajas iniciales
        contours_morph, _ = cv2.findContours(morph, cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_SIMPLE)
        initial_boxes = []
        for c in contours_morph:
            x, y, w, h = cv2.boundingRect(c)
            # Ignorar ruido microscópico
            if w > 2 and h > 5:
                initial_boxes.append((x, y, w, h))
                
        initial_boxes = sorted(initial_boxes, key=lambda b: b[0])
        
        # 5. Cajas Finales (Aplicar filtros geométricos)
        img_final_boxes = img.copy()
        final_boxes = []
        
        for (x, y, w, h) in initial_boxes:
            # Filtros geométricos
            # Altura min 30%, max 95%. Ancho min 4px.
            if h > h_img * 0.30 and h < h_img * 0.95 and w >= 4 and w < w_img * 0.45 and h > w * 0.5:
                final_boxes.append((x, y, w, h))
                cv2.rectangle(img_final_boxes, (x, y), (x+w, y+h), (0, 255, 0), 2)
            else:
                cv2.rectangle(img_final_boxes, (x, y), (x+w, y+h), (0, 0, 255), 2)
                
        final_boxes = sorted(final_boxes, key=lambda b: b[0])
        time_cv = (time.perf_counter() - start_time_cv) * 1000
        
        # 5. Inferencia PyTorch
        final_digits = []
        confidences = []
        infer_times = []
        
        img_pred = img.copy()
        
        for idx, (x, y, w, h) in enumerate(final_boxes):
            # RECORTES CUADRADOS NATURALES (Natural Square Cropping)
            # Para evitar que el color sintético del padding confunda a la CNN (creando
            # líneas falsas y transformando un 1 en un 6 u 8), expandimos la caja a un cuadrado
            # directamente sobre la imagen original, usando el fondo real del LCD.
            side = max(w, h) + 8
            cx = x + w // 2
            cy = y + h // 2
            
            x1 = cx - side // 2
            y1 = cy - side // 2
            x2 = x1 + side
            y2 = y1 + side
            
            x1_clip = max(0, x1)
            y1_clip = max(0, y1)
            x2_clip = min(w_img, x2)
            y2_clip = min(h_img, y2)
            
            crop = img[y1_clip:y2_clip, x1_clip:x2_clip]
            
            # Si el recuadro se sale de los bordes de la imagen, replicamos los píxeles del borde
            top = max(0, -y1)
            bottom = max(0, y2 - h_img)
            left = max(0, -x1)
            right = max(0, x2 - w_img)
            
            square = cv2.copyMakeBorder(crop, top, bottom, left, right, cv2.BORDER_REPLICATE)
                
            final_32 = cv2.resize(square, (32, 32))
            crop_rgb = cv2.cvtColor(final_32, cv2.COLOR_BGR2RGB)
            img_pil = Image.fromarray(crop_rgb)
            
            input_tensor = self.transform(img_pil).unsqueeze(0).to(self.device)
            
            start_infer = time.perf_counter()
            with torch.no_grad():
                outputs = self.model(input_tensor)
                probs = torch.nn.functional.softmax(outputs, dim=1)[0]
                conf, pred_idx = torch.max(probs, 0)
            end_infer = time.perf_counter()
            
            pred_char = self.classes[pred_idx.item()]
            final_digits.append(pred_char)
            confidences.append(conf.item() * 100)
            infer_times.append((end_infer - start_infer) * 1000)
            
            cv2.rectangle(img_pred, (x, y), (x+w, y+h), (0, 255, 0), 2)
            cv2.putText(img_pred, f"{pred_char} ({conf.item()*100:.0f}%)", (x, y-5), cv2.FONT_HERSHEY_SIMPLEX, 0.7, (0, 255, 0), 2)

        # 6. Renderizar Grid de DEBUG
        self.draw_text(img, "1. ROI Original")
        self.draw_text(img_thresh, "2. Threshold (Raw)")
        self.draw_text(img_raw_contours, "3. Contornos (Rojo=Basura, Verde=Ok)")
        self.draw_text(img_morph, "4. Morfologia (Join)")
        self.draw_text(img_final_boxes, "5. Cajas Geométricas")
        self.draw_text(img_pred, "6. Predicción PyTorch")
        
        row1 = np.hstack([img, img_thresh, img_raw_contours])
        row2 = np.hstack([img_morph, img_final_boxes, img_pred])
        grid = np.vstack([row1, row2])
        
        # Escalar grid para que quepa en pantalla
        screen_w = self.top.winfo_screenwidth() - 50
        screen_h = self.top.winfo_screenheight() - 250
        
        scale_w = screen_w / grid.shape[1]
        scale_h = screen_h / grid.shape[0]
        scale = min(scale_w, scale_h, 1.0)
        
        if scale < 1.0:
            grid = cv2.resize(grid, (int(grid.shape[1] * scale), int(grid.shape[0] * scale)))
            
        img_tk = ImageTk.PhotoImage(Image.fromarray(cv2.cvtColor(grid, cv2.COLOR_BGR2RGB)))
        self.canvas_main.config(width=img_tk.width(), height=img_tk.height())
        self.canvas_main.create_image(0, 0, anchor=tk.NW, image=img_tk)
        self.canvas_main.image = img_tk
        
        if final_boxes:
            peso_final = "".join(final_digits)
            avg_conf = sum(confidences) / len(confidences)
            total_infer = sum(infer_times)
            
            self.lbl_result.config(text=f"Dígitos Detectados: {len(final_boxes)} | Lectura: {peso_final} g", fg="#00ff00")
            self.lbl_stats.config(text=f"Confianza Media: {avg_conf:.1f}% | Segmentación CV2: {time_cv:.1f}ms | Inferencia CNN: {total_infer:.1f}ms")
            print(f"[{self.filename}] -> Segmentó {len(final_boxes)} dígitos -> Leyó: {peso_final} (Conf: {avg_conf:.1f}%)")
        else:
            self.lbl_result.config(text="0 Dígitos Encontrados", fg="#ff4444")
            self.lbl_stats.config(text=f"Segmentación fallida. Revisa el paso 3 y 5 en el panel de Debug.")
            print(f"[{self.filename}] -> 0 dígitos detectados.")

# ==========================================
# 3. EJECUCIÓN PRINCIPAL
# ==========================================
def main():
    model, meta, device = load_inference_model()
    if not model:
        return
        
    transform = transforms.Compose([
        transforms.Resize((32, 32)),
        transforms.ToTensor(),
        transforms.Normalize(meta['mean'], meta['std'])
    ])
    
    root = tk.Tk()
    root.withdraw()
    
    print("======================================================")
    print("   PRUEBA DE SEGMENTACIÓN COMPLETA (MODO DEBUG)")
    print("======================================================")
    print("Por favor selecciona recortes (pantalla completa o ROI) de tu báscula.")
    
    while True:
        file_paths = filedialog.askopenfilenames(
            title="Selecciona recortes de pantalla (ROI)",
            filetypes=[("Imágenes", "*.jpg *.jpeg *.png")]
        )
        
        if not file_paths:
            print("\nProceso terminado por el usuario.")
            break
            
        for path in file_paths:
            SegmentationDebugger(root, path, model, transform, meta['classes'], device)
            
        continuar = messagebox.askyesno("Prueba Finalizada", "¿Deseas probar otras fotografías de pantalla?")
        if not continuar:
            break

if __name__ == "__main__":
    main()
