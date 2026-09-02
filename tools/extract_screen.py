import cv2
import os
import argparse
import tkinter as tk
from PIL import Image, ImageTk

class CropTool:
    def __init__(self, src_dir, dst_dir):
        self.src_dir = src_dir
        self.dst_dir = dst_dir
        os.makedirs(dst_dir, exist_ok=True)
        
        # Obtener todas las imágenes ordenadas
        self.files = sorted([f for f in os.listdir(src_dir) if f.lower().endswith(('.jpg', '.png'))])
        
        # Filtrar las que ya están procesadas
        self.pending_files = []
        for f in self.files:
            out_name = f"{os.path.splitext(f)[0]}_screen{os.path.splitext(f)[1]}"
            if not os.path.exists(os.path.join(dst_dir, out_name)):
                self.pending_files.append(f)
                
        if not self.pending_files:
            print("¡Todas las imágenes ya han sido procesadas!")
            return
            
        self.current_idx = 0
        self.last_bbox = None # Recordar el último recuadro dibujado (x, y, w, h)
        self.scale = 1.0
        self.current_image = None
        
        # Interfaz gráfica
        self.root = tk.Tk()
        self.root.title("Herramienta de Recorte Manual Rápido (ENTER = Confirmar, ESC = Salir)")
        
        self.canvas = tk.Canvas(self.root, cursor="cross")
        self.canvas.pack(fill=tk.BOTH, expand=True)
        
        self.rect_id = None
        self.start_x = 0
        self.start_y = 0
        
        self.canvas.bind("<ButtonPress-1>", self.on_press)
        self.canvas.bind("<B1-Motion>", self.on_drag)
        self.canvas.bind("<ButtonRelease-1>", self.on_release)
        self.root.bind("<Return>", self.on_confirm)
        self.root.bind("<space>", self.on_confirm)
        self.root.bind("<Escape>", lambda e: self.root.destroy())
        
        self.load_image()
        self.root.mainloop()
        
    def load_image(self):
        if self.current_idx >= len(self.pending_files):
            print("¡Has terminado de procesar todas las imágenes!")
            self.root.destroy()
            return
            
        filename = self.pending_files[self.current_idx]
        self.current_image_path = os.path.join(self.src_dir, filename)
        
        # Cargar con PIL
        img = Image.open(self.current_image_path)
        w, h = img.size
        
        # Ajustar a pantalla (máximo 800px alto)
        self.scale = 1.0
        if h > 800:
            self.scale = 800.0 / h
            img = img.resize((int(w * self.scale), int(h * self.scale)), Image.Resampling.LANCZOS)
            
        self.tk_img = ImageTk.PhotoImage(img)
        self.canvas.config(width=self.tk_img.width(), height=self.tk_img.height())
        self.canvas.create_image(0, 0, anchor=tk.NW, image=self.tk_img)
        
        self.root.title(f"[{self.current_idx + 1}/{len(self.pending_files)}] {filename} | Dibuja y presiona ENTER")
        self.rect_id = None
        
        # Si ya teníamos un cuadro anterior, dibujarlo por defecto
        if self.last_bbox is not None:
            ox, oy, ow, oh = self.last_bbox
            # Escalar a la vista actual
            sx, sy, sw, sh = ox * self.scale, oy * self.scale, ow * self.scale, oh * self.scale
            self.rect_id = self.canvas.create_rectangle(sx, sy, sx+sw, sy+sh, outline='lime', width=3)
            # Guardar coordenadas de la interfaz
            self.start_x, self.start_y = sx, sy
            self.current_bbox_tk = (sx, sy, sx+sw, sy+sh)
            
    def on_press(self, event):
        self.start_x, self.start_y = event.x, event.y
        if self.rect_id:
            self.canvas.delete(self.rect_id)
        self.rect_id = self.canvas.create_rectangle(self.start_x, self.start_y, self.start_x, self.start_y, outline='lime', width=3)
        self.current_bbox_tk = None
        
    def on_drag(self, event):
        if self.rect_id:
            self.canvas.coords(self.rect_id, self.start_x, self.start_y, event.x, event.y)
            
    def on_release(self, event):
        end_x, end_y = event.x, event.y
        if abs(end_x - self.start_x) > 10 and abs(end_y - self.start_y) > 10:
            self.current_bbox_tk = (min(self.start_x, end_x), min(self.start_y, end_y), max(self.start_x, end_x), max(self.start_y, end_y))
        else:
            if self.rect_id:
                self.canvas.delete(self.rect_id)
                self.rect_id = None
            
    def on_confirm(self, event):
        if self.rect_id and hasattr(self, 'current_bbox_tk') and self.current_bbox_tk is not None:
            # Obtener coordenadas de Tkinter
            x1, y1, x2, y2 = self.current_bbox_tk
            
            # Reescalar al tamaño original de la imagen
            ox = int(x1 / self.scale)
            oy = int(y1 / self.scale)
            ow = int((x2 - x1) / self.scale)
            oh = int((y2 - y1) / self.scale)
            
            # Guardar la última selección para la siguiente foto
            self.last_bbox = (ox, oy, ow, oh)
            
            # Recortar usando OpenCV para guardar con la mejor calidad
            cv_img = cv2.imread(self.current_image_path)
            crop = cv_img[oy:oy+oh, ox:ox+ow]
            
            # Guardar el recorte
            filename = self.pending_files[self.current_idx]
            out_name = f"{os.path.splitext(filename)[0]}_screen{os.path.splitext(filename)[1]}"
            cv2.imwrite(os.path.join(self.dst_dir, out_name), crop)
            
            print(f"Guardado: {out_name}")
            
            # Pasar a la siguiente
            self.current_idx += 1
            self.load_image()
        else:
            print("Por favor, dibuja el recuadro primero.")

if __name__ == "__main__":
    parser = argparse.ArgumentParser(description="Herramienta rápida de recorte manual")
    parser.add_argument("--src", default="data/bascula_real/originales", help="Carpeta origen")
    parser.add_argument("--dst", default="data/bascula_real/recortes", help="Carpeta destino")
    args = parser.parse_args()
    
    print("Iniciando herramienta de recorte manual rápido...")
    CropTool(args.src, args.dst)
