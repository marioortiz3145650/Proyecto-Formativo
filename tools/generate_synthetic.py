import cv2
import numpy as np
import os
import random
import uuid

def extract_colors_from_real():
    base = "data/dataset_real"
    bg_colors = []
    fg_colors = []
    
    for c in range(10):
        c_dir = os.path.join(base, str(c))
        if not os.path.exists(c_dir): continue
        files = [f for f in os.listdir(c_dir) if f.lower().endswith('.jpg')]
        for f in files[:5]:
            img = cv2.imread(os.path.join(c_dir, f))
            if img is not None:
                bg = np.median(img[0:3, :], axis=(0,1))
                center = img[8:24, 8:24]
                gray = cv2.cvtColor(center, cv2.COLOR_BGR2GRAY)
                
                bg_gray = np.median(cv2.cvtColor(np.uint8([[bg]]), cv2.COLOR_BGR2GRAY))
                if bg_gray > 127:
                    min_val = np.min(gray)
                    mask = gray < min_val + 20
                else:
                    max_val = np.max(gray)
                    mask = gray > max_val - 20
                    
                fg = np.median(center[mask], axis=0) if np.any(mask) else bg - 50
                
                # Forzar contraste mínimo realista (40 puntos)
                if abs(np.mean(bg) - np.mean(fg)) < 40:
                    if bg_gray > 127:
                        fg = np.clip(fg - 50, 0, 255)
                    else:
                        fg = np.clip(fg + 50, 0, 255)
                        
                bg_colors.append(tuple(map(int, bg)))
                fg_colors.append(tuple(map(int, fg)))
                
    if not bg_colors:
        return [(130,150,110)], [(20,20,20)]
    return bg_colors, fg_colors

def get_segment_polygons():
    w = 12
    h = 22
    t = 3
    x_off = 10
    y_off = 5
    
    segs = {
        'A': [(x_off+1, y_off), (x_off+w-1, y_off), (x_off+w-t, y_off+t), (x_off+t+1, y_off+t)],
        'B': [(x_off+w, y_off+1), (x_off+w, y_off+h//2-1), (x_off+w-t, y_off+h//2-t+1), (x_off+w-t, y_off+t+1)],
        'C': [(x_off+w, y_off+h//2+1), (x_off+w, y_off+h-1), (x_off+w-t, y_off+h-t-1), (x_off+w-t, y_off+h//2+t-1)],
        'D': [(x_off+1, y_off+h), (x_off+w-1, y_off+h), (x_off+w-t, y_off+h-t), (x_off+t+1, y_off+h-t)],
        'E': [(x_off, y_off+h//2+1), (x_off, y_off+h-1), (x_off+t, y_off+h-t-1), (x_off+t, y_off+h//2+t-1)],
        'F': [(x_off, y_off+1), (x_off, y_off+h//2-1), (x_off+t, y_off+h//2-t+1), (x_off+t, y_off+t+1)],
        'G': [(x_off+1, y_off+h//2), (x_off+t+1, y_off+h//2-1), (x_off+w-t-1, y_off+h//2-1), 
              (x_off+w-1, y_off+h//2), (x_off+w-t-1, y_off+h//2+1), (x_off+t+1, y_off+h//2+1)]
    }
    return segs

DIGIT_MAP = {
    '0': ['A','B','C','D','E','F'], '1': ['B','C'], '2': ['A','B','G','E','D'],
    '3': ['A','B','G','C','D'], '4': ['F','G','B','C'], '5': ['A','F','G','C','D'],
    '6': ['A','F','E','D','C','G'], '7': ['A','B','C'], '8': ['A','B','C','D','E','F','G'],
    '9': ['A','B','C','D','F','G']
}

def generate_digit(digit, bg_color, fg_color):
    img = np.zeros((32, 32, 3), dtype=np.uint8)
    img[:] = bg_color
    
    bg_gray = sum(bg_color)/3
    is_light_bg = bg_gray > 127
    
    if is_light_bg:
        inactive_color = tuple(max(0, c - 15) for c in bg_color)
    else:
        inactive_color = tuple(min(255, c + 15) for c in bg_color)
        
    segs = get_segment_polygons()
    
    for s in segs.values():
        pts = np.array(s, np.int32)
        cv2.fillPoly(img, [pts], inactive_color)
        
    active = DIGIT_MAP[str(digit)]
    for a in active:
        pts = np.array(segs[a], np.int32)
        cv2.fillPoly(img, [pts], fg_color, lineType=cv2.LINE_AA)
        
    if random.random() > 0.2:
        shear = random.uniform(0.1, 0.25)
        M = np.float32([[1, shear, -shear*16], [0, 1, 0]])
        img = cv2.warpAffine(img, M, (32, 32), borderMode=cv2.BORDER_REPLICATE)
        
    return img

def apply_augmentations(img):
    if random.random() > 0.3:
        k = random.choice([3])
        img = cv2.GaussianBlur(img, (k, k), random.uniform(0.1, 0.8)) # Desenfoque más suave
        
    if random.random() > 0.2:
        noise = np.random.randint(-12, 12, img.shape, dtype=np.int16)
        img = np.clip(img.astype(np.int16) + noise, 0, 255).astype(np.uint8)
        
    if random.random() > 0.4:
        tx = random.uniform(-2, 2)
        ty = random.uniform(-2, 2)
        M = np.float32([[1, 0, tx], [0, 1, ty]])
        img = cv2.warpAffine(img, M, (32, 32), borderMode=cv2.BORDER_REPLICATE)
        
    if random.random() > 0.6:
        angle = random.uniform(-4, 4)
        M = cv2.getRotationMatrix2D((16, 16), angle, 1)
        img = cv2.warpAffine(img, M, (32, 32), borderMode=cv2.BORDER_REPLICATE)
        
    if random.random() > 0.4:
        h, w = img.shape[:2]
        gradient = np.zeros((h, w), dtype=np.float32)
        cv2.line(gradient, (0, random.randint(0, h)), (w, random.randint(0, h)), random.uniform(0.05, 0.2), thickness=h)
        grad_img = cv2.merge([gradient, gradient, gradient])
        # Usar blend moderado
        img = cv2.addWeighted(img, 1.0, (grad_img * 255).astype(np.uint8), 0.2, 0)
        
    return img

def is_readable(img):
    """
    Validación estricta de legibilidad. Si no cumple, se descarta.
    """
    gray = cv2.cvtColor(img, cv2.COLOR_BGR2GRAY)
    
    # 1. No completamente negra ni blanca (Mucho más estricto)
    mean_val = np.mean(gray)
    if mean_val < 50 or mean_val > 200:
        return False
        
    # 2. Análisis del área central (donde está el dígito)
    center = gray[6:26, 6:26]
    
    # Varianza mínima (si es menor, es una mancha uniforme/desenfocada)
    std_val = np.std(center)
    if std_val < 20:
        return False
        
    # Contraste mínimo real (antes era 35, ahora exigimos 65 para que sea legible)
    min_val, max_val, _, _ = cv2.minMaxLoc(center)
    if max_val - min_val < 65:
        return False
        
    return True

def generate_full_dataset(out_dir="data/dataset_sintetico", target_per_class=1000):
    real_dir = "data/dataset_real"
    real_counts = {}
    
    # Contar cuántas imágenes reales hay por clase
    for d in range(10):
        c_dir = os.path.join(real_dir, str(d))
        if os.path.exists(c_dir):
            real_counts[str(d)] = len([f for f in os.listdir(c_dir) if f.lower().endswith('.jpg')])
        else:
            real_counts[str(d)] = 0
            
    print("Extrayendo colores dominantes de la báscula real...")
    bg_colors, fg_colors = extract_colors_from_real()
    
    os.makedirs(out_dir, exist_ok=True)
    stats = {}
    
    print(f"\nGenerando dataset sintético completo...")
    print(f"Objetivo de balanceo: {target_per_class} imágenes totales por clase (Real + Sintético)")
    print("Aplicando validación de calidad ultra estricta. Las imágenes ilegibles serán descartadas...\n")
    
    for d in range(10):
        c_dir = os.path.join(out_dir, str(d))
        os.makedirs(c_dir, exist_ok=True)
        
        real_qty = real_counts[str(d)]
        to_generate = max(0, target_per_class - real_qty)
        
        generados = 0
        descartados = 0
        
        while generados < to_generate:
            bg = random.choice(bg_colors)
            bg = tuple(max(0, min(255, c + random.randint(-8, 8))) for c in bg)
            fg = random.choice(fg_colors)
            
            img = generate_digit(d, bg, fg)
            img = apply_augmentations(img)
            
            # FILTRO ESTRICTO DE CALIDAD
            if not is_readable(img):
                descartados += 1
                continue
            
            cv2.imwrite(os.path.join(c_dir, f"synth_{uuid.uuid4().hex[:8]}.jpg"), img)
            generados += 1
            
        stats[str(d)] = {'gen': generados, 'desc': descartados, 'real': real_qty, 'total': real_qty + generados}
        print(f"Clase {d} completada -> Reales: {real_qty:3d} | Sintéticas generadas: {generados:4d} | Descartadas: {descartados:4d}")
        
    print("\n" + "="*55)
    print("--- REPORTE FINAL DE BALANCEO Y GENERACIÓN ---")
    print("="*55)
    print("Clase | Reales | Sintéticas | Descartadas | TOTAL FINAL")
    print("-" * 55)
    
    total_real = 0
    total_sint = 0
    total_desc = 0
    total_final = 0
    
    for d in range(10):
        s = stats[str(d)]
        total_real += s['real']
        total_sint += s['gen']
        total_desc += s['desc']
        total_final += s['total']
        print(f"  {d}   |  {s['real']:4d}  |    {s['gen']:4d}    |     {s['desc']:4d}    |  {s['total']:4d}")
        
    print("-" * 55)
    print(f"TOTAL |  {total_real:4d}  |    {total_sint:4d}    |     {total_desc:4d}    | {total_final:5d}")
    print("="*55)
    print("\nEl dataset sintético ha sido generado con éxito en 'data/dataset_sintetico/'.")
    print("Todas las clases están ahora perfectamente balanceadas y limpias de imágenes ilegibles.")

if __name__ == "__main__":
    generate_full_dataset()
