import os
import sys
import shutil
import tkinter as tk
from tkinter import ttk, messagebox
from PIL import Image, ImageTk

class DatasetViewerApp:
    def __init__(self, root):
        self.root = root
        self.root.title("Visor y Limpiador de Dataset de Dígitos")
        self.root.geometry("1100x800")
        
        self.base_dir = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
        
        # Paths - Ajustado inteligentemente porque dataset_real tiene las clases 0-9
        self.real_dir = os.path.join(self.base_dir, "data", "dataset_real")
        self.synth_dir = os.path.join(self.base_dir, "data", "dataset_sintetico")
        self.real_discard_dir = os.path.join(self.base_dir, "data", "dataset_real_descartados")
        self.synth_discard_dir = os.path.join(self.base_dir, "data", "dataset_sintetico_descartados")
        
        # Verify if bascula_real/recortes has the classes instead, fallback
        alt_real = os.path.join(self.base_dir, "data", "bascula_real", "recortes")
        if os.path.exists(os.path.join(alt_real, "0")):
            self.real_dir = alt_real
            self.real_discard_dir = os.path.join(self.base_dir, "data", "bascula_real", "recortes_descartados")
            
        os.makedirs(self.real_discard_dir, exist_ok=True)
        os.makedirs(self.synth_discard_dir, exist_ok=True)

        # State
        self.undo_stack = [] # list of (original_path, discarded_path)
        
        # Setup UI
        self.notebook = ttk.Notebook(root)
        self.notebook.pack(fill=tk.BOTH, expand=True, padx=10, pady=10)
        
        self.tab_real = ttk.Frame(self.notebook)
        self.tab_synth = ttk.Frame(self.notebook)
        
        self.notebook.add(self.tab_real, text="📷 IMÁGENES REALES")
        self.notebook.add(self.tab_synth, text="🤖 IMÁGENES SINTÉTICAS")
        
        self.manager_real = TabManager(self.tab_real, self.real_dir, self.real_discard_dir, self)
        self.manager_synth = TabManager(self.tab_synth, self.synth_dir, self.synth_discard_dir, self)
        
        # Bottom controls
        bottom_frame = tk.Frame(root)
        bottom_frame.pack(fill=tk.X, padx=10, pady=10)
        
        tk.Button(bottom_frame, text="↩️ Deshacer Último Descarte", command=self.undo_last, font=("Arial", 12), bg="#F59E0B", fg="white").pack(side=tk.LEFT, padx=5)
        tk.Button(bottom_frame, text="📊 Ver Reporte Final", command=self.show_report, font=("Arial", 12), bg="#3B82F6", fg="white").pack(side=tk.RIGHT, padx=5)

    def undo_last(self):
        if not self.undo_stack:
            messagebox.showinfo("Deshacer", "No hay acciones para deshacer.")
            return
            
        orig_path, disc_path = self.undo_stack.pop()
        if os.path.exists(disc_path):
            os.makedirs(os.path.dirname(orig_path), exist_ok=True)
            shutil.move(disc_path, orig_path)
            self.manager_real.reload_if_needed(orig_path)
            self.manager_synth.reload_if_needed(orig_path)
            messagebox.showinfo("Deshacer", f"Imagen restaurada:\n{os.path.basename(orig_path)}")
        else:
            messagebox.showerror("Error", "No se encontró la imagen descartada.")

    def show_report(self):
        report = "REPORTE FINAL DE LIMPIEZA\n\nClase | Reales | Sintéticas | Descartadas (R+S)\n"
        report += "-"*50 + "\n"
        
        for c in range(10):
            c_str = str(c)
            real_cnt = len(os.listdir(os.path.join(self.real_dir, c_str))) if os.path.exists(os.path.join(self.real_dir, c_str)) else 0
            synth_cnt = len(os.listdir(os.path.join(self.synth_dir, c_str))) if os.path.exists(os.path.join(self.synth_dir, c_str)) else 0
            
            disc_r = len(os.listdir(os.path.join(self.real_discard_dir, c_str))) if os.path.exists(os.path.join(self.real_discard_dir, c_str)) else 0
            disc_s = len(os.listdir(os.path.join(self.synth_discard_dir, c_str))) if os.path.exists(os.path.join(self.synth_discard_dir, c_str)) else 0
            
            report += f"  {c}   |   {real_cnt:<4} |    {synth_cnt:<6} |    {disc_r + disc_s}\n"
            
        messagebox.showinfo("Estadísticas", report)


class TabManager:
    def __init__(self, parent, source_dir, discard_dir, app):
        self.parent = parent
        self.source_dir = source_dir
        self.discard_dir = discard_dir
        self.app = app
        
        self.images = [] # list of dict: {path, class, name}
        self.filtered_images = []
        self.current_filter = "Todos"
        
        self.page_size = 12
        self.current_page = 0
        
        self.setup_ui()
        self.load_data()
        
    def setup_ui(self):
        # Stats & Filters
        top_frame = tk.Frame(self.parent)
        top_frame.pack(fill=tk.X, pady=5)
        
        self.lbl_stats = tk.Label(top_frame, text="", font=("Arial", 11, "bold"))
        self.lbl_stats.pack(side=tk.LEFT, padx=10)
        
        filter_frame = tk.Frame(top_frame)
        filter_frame.pack(side=tk.RIGHT, padx=10)
        tk.Label(filter_frame, text="Filtro:").pack(side=tk.LEFT)
        
        self.combo_filter = ttk.Combobox(filter_frame, values=["Todos"] + [str(i) for i in range(10)], state="readonly", width=8)
        self.combo_filter.current(0)
        self.combo_filter.pack(side=tk.LEFT, padx=5)
        self.combo_filter.bind("<<ComboboxSelected>>", self.on_filter_change)
        
        # Gallery Grid
        self.gallery_frame = tk.Frame(self.parent)
        self.gallery_frame.pack(fill=tk.BOTH, expand=True, pady=10)
        
        # Configurar grid 4x3
        for i in range(4): self.gallery_frame.columnconfigure(i, weight=1)
        for i in range(3): self.gallery_frame.rowconfigure(i, weight=1)
        
        self.image_widgets = []
        for i in range(self.page_size):
            frame = tk.Frame(self.gallery_frame, bd=1, relief=tk.RAISED)
            frame.grid(row=i//4, column=i%4, sticky="nsew", padx=5, pady=5)
            
            lbl_img = tk.Label(frame)
            lbl_img.pack(expand=True)
            
            lbl_info = tk.Label(frame, text="", font=("Arial", 9))
            lbl_info.pack()
            
            btn_del = tk.Button(frame, text="🗑️ Eliminar", bg="#EF4444", fg="white")
            btn_del.pack(fill=tk.X, padx=5, pady=2)
            
            self.image_widgets.append({
                "frame": frame,
                "lbl_img": lbl_img,
                "lbl_info": lbl_info,
                "btn_del": btn_del,
                "data": None
            })
            
        # Navigation
        nav_frame = tk.Frame(self.parent)
        nav_frame.pack(fill=tk.X, pady=5)
        
        tk.Button(nav_frame, text="<< Primera", command=self.go_first).pack(side=tk.LEFT, padx=5)
        tk.Button(nav_frame, text="< Anterior", command=self.go_prev).pack(side=tk.LEFT, padx=5)
        
        self.lbl_page = tk.Label(nav_frame, text="Página 1/1")
        self.lbl_page.pack(side=tk.LEFT, expand=True)
        
        tk.Button(nav_frame, text="Siguiente >", command=self.go_next).pack(side=tk.RIGHT, padx=5)
        tk.Button(nav_frame, text="Última >>", command=self.go_last).pack(side=tk.RIGHT, padx=5)

    def load_data(self):
        self.images = []
        if os.path.exists(self.source_dir):
            for c in range(10):
                c_dir = os.path.join(self.source_dir, str(c))
                if os.path.exists(c_dir):
                    for f in os.listdir(c_dir):
                        if f.lower().endswith(('.png', '.jpg', '.jpeg')):
                            self.images.append({
                                "path": os.path.join(c_dir, f),
                                "class": str(c),
                                "name": f
                            })
        self.apply_filter()

    def apply_filter(self):
        if self.current_filter == "Todos":
            self.filtered_images = self.images
        else:
            self.filtered_images = [img for img in self.images if img["class"] == self.current_filter]
        
        self.current_page = 0
        self.update_view()

    def on_filter_change(self, event):
        self.current_filter = self.combo_filter.get()
        self.apply_filter()

    def update_view(self):
        total = len(self.filtered_images)
        total_pages = max(1, (total + self.page_size - 1) // self.page_size)
        self.lbl_page.config(text=f"Página {self.current_page + 1} / {total_pages} | {total} imágenes")
        
        # Stats
        total_orig = len(self.images)
        discarded = 0
        if os.path.exists(self.discard_dir):
            for root, _, files in os.walk(self.discard_dir):
                discarded += len([f for f in files if f.endswith(('.png','.jpg','.jpeg'))])
        
        self.lbl_stats.config(text=f"Restantes: {total_orig} | Descartadas: {discarded}")
        
        start_idx = self.current_page * self.page_size
        
        for i, w in enumerate(self.image_widgets):
            idx = start_idx + i
            if idx < total:
                img_data = self.filtered_images[idx]
                w["data"] = img_data
                
                # Load image
                try:
                    pil_img = Image.open(img_data["path"])
                    # Resize for grid (approx 120x120)
                    pil_img = pil_img.resize((120, 120), Image.LANCZOS)
                    tk_img = ImageTk.PhotoImage(pil_img)
                    w["lbl_img"].config(image=tk_img)
                    w["lbl_img"].image = tk_img # keep ref
                    
                    w["lbl_info"].config(text=f"Clase: {img_data['class']}\nIdx: {idx+1}/{total}\n{img_data['name']}")
                    w["btn_del"].config(command=lambda d=img_data: self.delete_image(d), state=tk.NORMAL)
                    w["frame"].grid()
                except Exception as e:
                    w["frame"].grid_remove()
            else:
                w["frame"].grid_remove()

    def delete_image(self, img_data):
        ans = messagebox.askyesno("Confirmar Descarte", f"¿Descartar esta imagen?\n\nArchivo: {img_data['name']}\nClase: {img_data['class']}")
        if ans:
            orig_path = img_data['path']
            c_str = img_data['class']
            
            dest_dir = os.path.join(self.discard_dir, c_str)
            os.makedirs(dest_dir, exist_ok=True)
            dest_path = os.path.join(dest_dir, img_data['name'])
            
            try:
                shutil.move(orig_path, dest_path)
                self.app.undo_stack.append((orig_path, dest_path))
                
                # Update lists
                self.images = [i for i in self.images if i['path'] != orig_path]
                self.filtered_images = [i for i in self.filtered_images if i['path'] != orig_path]
                
                # Ajustar página si queda vacía
                total_pages = max(1, (len(self.filtered_images) + self.page_size - 1) // self.page_size)
                if self.current_page >= total_pages:
                    self.current_page = total_pages - 1
                    
                self.update_view()
            except Exception as e:
                messagebox.showerror("Error", f"No se pudo mover el archivo: {e}")

    def go_prev(self):
        if self.current_page > 0:
            self.current_page -= 1
            self.update_view()

    def go_next(self):
        total_pages = max(1, (len(self.filtered_images) + self.page_size - 1) // self.page_size)
        if self.current_page < total_pages - 1:
            self.current_page += 1
            self.update_view()
            
    def go_first(self):
        self.current_page = 0
        self.update_view()
        
    def go_last(self):
        total_pages = max(1, (len(self.filtered_images) + self.page_size - 1) // self.page_size)
        self.current_page = total_pages - 1
        self.update_view()

    def reload_if_needed(self, restored_path):
        if self.source_dir in restored_path:
            self.load_data()

if __name__ == "__main__":
    root = tk.Tk()
    app = DatasetViewerApp(root)
    root.mainloop()
