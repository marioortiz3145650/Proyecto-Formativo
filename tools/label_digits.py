import cv2
import os
import argparse
import tkinter as tk
from tkinter import messagebox
from PIL import Image, ImageTk
import uuid
import numpy as np

class DigitLabeler:
    def __init__(self, src_dir, dst_dir):
        self.src_dir = src_dir
        self.dst_dir = dst_dir
        
        # Crear estructura de carpetas
        for i in range(10):
            os.makedirs(os.path.join(dst_dir, str(i)), exist_ok=True)
            
        self.files = sorted([f for f in os.listdir(src_dir) if f.lower().endswith(('.jpg', '.png'))])
        
        if not self.files:
            print("No se encontraron recortes en", src_dir)
            return
            
        self.current_idx = 0
        self.current_boxes = []
        self.manual_boxes = []  # Para recuadros dibujados manualmente
        self.scale = 1.0
        
        self.root = tk.Tk()
        self.root.title("Etiquetado Semiautomático de Dígitos")
        
        # UI Elements
        self.info_lbl = tk.Label(self.root, text="", font=("Arial", 14))
        self.info_lbl.pack(pady=5)
        
        self.canvas = tk.Canvas(self.root, bg="gray", cursor="cross")
        self.canvas.pack(padx=10, pady=10)
        
        frame_input = tk.Frame(self.root)
        frame_input.pack(pady=5)
        
        tk.Label(frame_input, text="Peso en pantalla:", font=("Arial", 12)).pack(side=tk.LEFT, padx=5)
        self.entry = tk.Entry(frame_input, font=("Arial", 16), width=10, justify="center")
        self.entry.pack(side=tk.LEFT, padx=5)
        self.entry.focus_set()
        
        btn_frame = tk.Frame(self.root)
        btn_frame.pack(pady=5)
        
        tk.Button(btn_frame, text="Guardar (ENTER)", command=self.save_and_next, bg="green", fg="white", font=("Arial", 10, "bold")).pack(side=tk.LEFT, padx=10)
        tk.Button(btn_frame, text="Omitir (ESC)", command=self.skip_and_next, bg="orange", font=("Arial", 10)).pack(side=tk.LEFT, padx=10)
        tk.Button(btn_frame, text="Borrar Manuales (Click Der)", command=self.clear_manual, bg="gray", fg="white", font=("Arial", 10)).pack(side=tk.LEFT, padx=10)
        
        self.root.bind("<Return>", lambda e: self.save_and_next())
        self.root.bind("<Escape>", lambda e: self.skip_and_next())
        
        # Eventos del mouse para dibujo manual
        self.start_x = self.start_y = 0
        self.temp_rect = None
        self.canvas.bind("<ButtonPress-1>", self.on_press)
        self.canvas.bind("<B1-Motion>", self.on_drag)
        self.canvas.bind("<ButtonRelease-1>", self.on_release)
        self.canvas.bind("<ButtonPress-3>", lambda e: self.clear_manual()) # Clic derecho borra
        
        self.load_image()
        self.root.mainloop()
        
    def find_digit_boxes(self, img):
        gray = cv2.cvtColor(img, cv2.COLOR_BGR2GRAY)
        thresh = cv2.adaptiveThreshold(gray, 255, cv2.ADAPTIVE_THRESH_GAUSSIAN_C, cv2.THRESH_BINARY_INV, 21, 10)
        kernel = cv2.getStructuringElement(cv2.MORPH_RECT, (3, 7))
        morph = cv2.morphologyEx(thresh, cv2.MORPH_CLOSE, kernel)
        contours, _ = cv2.findContours(morph, cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_SIMPLE)
        
        boxes = []
        h_img, w_img = img.shape[:2]
        
        for c in contours:
            x, y, w, h = cv2.boundingRect(c)
            if h > h_img * 0.35 and w > 8 and h > w * 0.8:
                boxes.append((x, y, w, h))
                
        return sorted(boxes, key=lambda b: b[0])
        
    def load_image(self):
        if self.current_idx >= len(self.files):
            messagebox.showinfo("Fin", "¡Has procesado todas las imágenes!")
            self.root.destroy()
            return
            
        self.entry.delete(0, tk.END)
        self.manual_boxes = []
        self.info_lbl.config(text=f"Imagen {self.current_idx + 1} / {len(self.files)}")
        
        filename = self.files[self.current_idx]
        self.current_image_path = os.path.join(self.src_dir, filename)
        self.cv_img = cv2.imread(self.current_image_path)
        
        self.current_boxes = self.find_digit_boxes(self.cv_img)
        self.update_canvas()
        
    def clear_manual(self):
        self.manual_boxes = []
        self.update_canvas()
        
    def on_press(self, event):
        self.start_x, self.start_y = event.x, event.y
        self.temp_rect = self.canvas.create_rectangle(self.start_x, self.start_y, self.start_x, self.start_y, outline='cyan', width=2)
        
    def on_drag(self, event):
        if self.temp_rect:
            self.canvas.coords(self.temp_rect, self.start_x, self.start_y, event.x, event.y)
            
    def on_release(self, event):
        if self.temp_rect:
            self.canvas.delete(self.temp_rect)
            self.temp_rect = None
            
        end_x, end_y = event.x, event.y
        if abs(end_x - self.start_x) > 10 and abs(end_y - self.start_y) > 10:
            # Re-escalar a imagen original
            x = int(min(self.start_x, end_x) / self.scale)
            y = int(min(self.start_y, end_y) / self.scale)
            w = int(abs(end_x - self.start_x) / self.scale)
            h = int(abs(end_y - self.start_y) / self.scale)
            
            self.manual_boxes.append((x, y, w, h))
            self.manual_boxes = sorted(self.manual_boxes, key=lambda b: b[0])
            self.update_canvas()

    def update_canvas(self):
        disp_img = self.cv_img.copy()
        
        # Determinar qué cajas usar
        boxes_to_draw = self.manual_boxes if self.manual_boxes else self.current_boxes
        color = (255, 255, 0) if self.manual_boxes else (0, 0, 255) # Cyan para manual, Rojo para auto
        
        for i, (x, y, w, h) in enumerate(boxes_to_draw):
            cv2.rectangle(disp_img, (x, y), (x+w, y+h), color, 2)
            cv2.putText(disp_img, str(i), (x, y-5), cv2.FONT_HERSHEY_SIMPLEX, 0.5, color, 1)
            
        # Redimensionar para la UI
        h_i, w_i = disp_img.shape[:2]
        self.scale = min(400/w_i, 200/h_i)
        new_w, new_h = int(w_i * self.scale), int(h_i * self.scale)
        disp_img = cv2.resize(disp_img, (new_w, new_h))
        
        # Convertir a PhotoImage
        img_pil = Image.fromarray(cv2.cvtColor(disp_img, cv2.COLOR_BGR2RGB))
        self.tk_img = ImageTk.PhotoImage(img_pil)
        
        self.canvas.delete("all")
        self.canvas.config(width=new_w, height=new_h)
        self.canvas.create_image(0, 0, anchor=tk.NW, image=self.tk_img)
        
    def save_and_next(self):
        val = self.entry.get().strip()
        if not val.isdigit():
            messagebox.showwarning("Error", "Por favor ingresa solo números enteros.")
            return
            
        active_boxes = self.manual_boxes if self.manual_boxes else self.current_boxes
            
        if len(active_boxes) < len(val):
            messagebox.showwarning("Faltan recuadros", f"Has escrito {len(val)} dígitos, pero solo hay {len(active_boxes)} recuadros.\n\nDibuja los recuadros faltantes manualmente con el ratón o presiona ESC para omitir.")
            return
            
        for i in range(len(val)):
            char = val[i]
            x, y, w, h = active_boxes[i]
            
            pad = 2
            y1 = max(0, y - pad)
            y2 = min(self.cv_img.shape[0], y + h + pad)
            x1 = max(0, x - pad)
            x2 = min(self.cv_img.shape[1], x + w + pad)
            
            digit_crop = self.cv_img[y1:y2, x1:x2]
            
            side = max(w, h) + 8
            square = np.zeros((side, side, 3), dtype=np.uint8)
            bg_color = np.median(digit_crop[0, :], axis=0) if digit_crop.size > 0 else [128,128,128]
            square[:] = bg_color
            
            y_off = (side - digit_crop.shape[0]) // 2
            x_off = (side - digit_crop.shape[1]) // 2
            
            if digit_crop.size > 0:
                square[y_off:y_off+digit_crop.shape[0], x_off:x_off+digit_crop.shape[1]] = digit_crop
                
            final_32 = cv2.resize(square, (32, 32))
            
            out_dir = os.path.join(self.dst_dir, char)
            filename = f"digit_{uuid.uuid4().hex[:8]}.jpg"
            cv2.imwrite(os.path.join(out_dir, filename), final_32)
            
        self.current_idx += 1
        self.load_image()
        
    def skip_and_next(self):
        self.current_idx += 1
        self.load_image()

if __name__ == "__main__":
    parser = argparse.ArgumentParser(description="Etiquetado y Extracción Automática de Dígitos")
    parser.add_argument("--src", default="data/bascula_real/recortes", help="Carpeta origen")
    parser.add_argument("--dst", default="data/dataset_real", help="Carpeta destino")
    args = parser.parse_args()
    DigitLabeler(args.src, args.dst)
