import os
import time
import json
import torch
import torch.nn as nn
from torchvision import transforms
from PIL import Image, ImageTk
import tkinter as tk
from tkinter import filedialog, messagebox

# ==========================================
# 1. DEFINICIÓN DEL MODELO (CNN)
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
        print(f"Error: No se encontró el modelo o los metadatos en {model_path}")
        return None, None, None
        
    with open(meta_path, 'r') as f:
        meta = json.load(f)
        
    device = torch.device("cuda" if torch.cuda.is_available() else "cpu")
    model = DigitCNN().to(device)
    
    model.load_state_dict(torch.load(model_path, map_location=device))
    model.eval() # Modo inferencia
    
    return model, meta, device

# ==========================================
# 2. SELECTOR ROI PERSONALIZADO (TKINTER)
# ==========================================
class ROIDialog:
    def __init__(self, parent, img_path, title):
        self.top = tk.Toplevel(parent)
        self.top.title(title)
        
        self.img = Image.open(img_path).convert("RGB")
        w, h = self.img.size
        
        self.scale = 1.0
        if h > 800:
            self.scale = 800.0 / h
            display_img = self.img.resize((int(w * self.scale), int(h * self.scale)), Image.Resampling.LANCZOS)
        else:
            display_img = self.img
            
        self.tk_img = ImageTk.PhotoImage(display_img)
        self.canvas = tk.Canvas(self.top, width=self.tk_img.width(), height=self.tk_img.height(), cursor="cross")
        self.canvas.pack()
        self.canvas.create_image(0, 0, anchor=tk.NW, image=self.tk_img)
        
        self.rect_id = None
        self.start_x = 0
        self.start_y = 0
        self.result_crop = None
        self.current_bbox_tk = None
        
        self.canvas.bind("<ButtonPress-1>", self.on_press)
        self.canvas.bind("<B1-Motion>", self.on_drag)
        self.canvas.bind("<ButtonRelease-1>", self.on_release)
        self.top.bind("<Return>", self.on_confirm)
        self.top.bind("<space>", self.on_skip)
        self.top.bind("<Escape>", self.on_skip)
        self.top.bind("<c>", self.on_skip)
        
        self.top.focus_force()
        self.top.wait_window(self.top)
        
    def on_press(self, event):
        self.start_x, self.start_y = event.x, event.y
        if self.rect_id:
            self.canvas.delete(self.rect_id)
        self.rect_id = self.canvas.create_rectangle(self.start_x, self.start_y, self.start_x, self.start_y, outline='lime', width=2)
        self.current_bbox_tk = None
        
    def on_drag(self, event):
        if self.rect_id:
            self.canvas.coords(self.rect_id, self.start_x, self.start_y, event.x, event.y)
            
    def on_release(self, event):
        end_x, end_y = event.x, event.y
        if abs(end_x - self.start_x) > 5 and abs(end_y - self.start_y) > 5:
            self.current_bbox_tk = (min(self.start_x, end_x), min(self.start_y, end_y), max(self.start_x, end_x), max(self.start_y, end_y))
        else:
            if self.rect_id:
                self.canvas.delete(self.rect_id)
                self.rect_id = None
                
    def on_confirm(self, event):
        if self.rect_id and self.current_bbox_tk:
            x1, y1, x2, y2 = self.current_bbox_tk
            ox, oy = int(x1 / self.scale), int(y1 / self.scale)
            ow, oh = int((x2 - x1) / self.scale), int((y2 - y1) / self.scale)
            
            self.result_crop = self.img.crop((ox, oy, ox+ow, oy+oh))
            self.top.destroy()
            
    def on_skip(self, event):
        self.result_crop = None
        self.top.destroy()

def main():
    model, meta, device = load_inference_model()
    if not model:
        return
        
    norm_mean = meta['mean']
    norm_std = meta['std']
    classes = meta['classes']
    
    transform = transforms.Compose([
        transforms.Resize((32, 32)),
        transforms.ToTensor(),
        transforms.Normalize(norm_mean, norm_std)
    ])
    
    root = tk.Tk()
    root.withdraw()
    
    print("======================================================")
    print("   HERRAMIENTA DE INFERENCIA EN VIVO (CON RECORTE ROI)")
    print("======================================================")
    print("Instrucciones:")
    print("1. Se abrirá una imagen.")
    print("2. Dibuja un rectángulo sobre UN SOLO DÍGITO y presiona ENTER.")
    print("3. Repite para probar otros dígitos en la misma imagen.")
    print("4. Para pasar a la siguiente imagen, presiona ESPACIO o la letra 'C'.")
    print("======================================================\n")
    
    while True:
        file_paths = filedialog.askopenfilenames(
            title="Selecciona fotografías completas de tu báscula",
            filetypes=[("Imágenes", "*.jpg *.jpeg *.png")]
        )
        
        if not file_paths:
            print("Proceso terminado por el usuario.")
            break
            
        for path in file_paths:
            filename = os.path.basename(path)
            print(f"\n--- Procesando: {filename} ---")
            
            roi_count = 1
            while True:
                title = f"Dígito #{roi_count} en {filename} | Dibuja recuadro -> ENTER (Espacio para saltar)"
                dialog = ROIDialog(root, path, title)
                
                img_pil = dialog.result_crop
                if img_pil is None:
                    # Usuario presionó espacio/c para saltar a la siguiente imagen
                    break
                
                # Preprocesar e Inferir
                input_tensor = transform(img_pil).unsqueeze(0).to(device)
                
                start_time = time.perf_counter()
                with torch.no_grad():
                    outputs = model(input_tensor)
                    probabilities = torch.nn.functional.softmax(outputs, dim=1)[0]
                    confidence, predicted_idx = torch.max(probabilities, 0)
                end_time = time.perf_counter()
                
                pred_class = classes[predicted_idx.item()]
                conf_pct = confidence.item() * 100
                ms_elapsed = (end_time - start_time) * 1000
                
                print(f" [Dígito {roi_count}] -> Detectó: {pred_class} | Confianza: {conf_pct:.2f}% | Tiempo: {ms_elapsed:.2f} ms")
                roi_count += 1
                
        continuar = messagebox.askyesno("Prueba Exitosa", "¿Deseas probar otras fotografías nuevas?")
        if not continuar:
            print("\nPrueba de inferencia finalizada.")
            break

if __name__ == "__main__":
    main()
