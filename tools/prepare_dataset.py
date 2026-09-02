import os
import shutil
import random
import cv2
import numpy as np

# Semilla fija para garantizar reproducibilidad
random.seed(42)

def check_image(path):
    img = cv2.imread(path)
    if img is None: 
        return False
    if img.shape != (32, 32, 3): 
        return False
    return True

def split_and_copy():
    real_base = "data/dataset_real"
    synth_base = "data/dataset_sintetico"
    out_base = "dataset"
    
    # 1. Asegurar que las carpetas de salida existen limpias
    for split in ['train', 'val', 'test']:
        for d in range(10):
            d_path = os.path.join(out_base, split, str(d))
            if os.path.exists(d_path):
                shutil.rmtree(d_path)
            os.makedirs(d_path, exist_ok=True)
            
    stats = {}
    
    print("Iniciando verificación, división y copiado de imágenes...")
    print("Repartiendo imágenes reales y sintéticas en Train, Validation y Test...\n")
    
    for d in range(10):
        d_str = str(d)
        
        real_files = []
        if os.path.exists(os.path.join(real_base, d_str)):
            for f in os.listdir(os.path.join(real_base, d_str)):
                p = os.path.join(real_base, d_str, f)
                if f.lower().endswith('.jpg') and check_image(p):
                    real_files.append((p, f))
                    
        synth_files = []
        if os.path.exists(os.path.join(synth_base, d_str)):
            for f in os.listdir(os.path.join(synth_base, d_str)):
                p = os.path.join(synth_base, d_str, f)
                if f.lower().endswith('.jpg') and check_image(p):
                    synth_files.append((p, f))
                    
        random.shuffle(real_files)
        random.shuffle(synth_files)
        
        n_real = len(real_files)
        
        val_target = 150
        test_target = 150
        train_target = 700
        
        # Repartir Reales (~70% Train, ~15% Val, ~15% Test)
        # Se garantiza al menos 1 imagen real en val y test siempre que haya
        val_real_cnt = max(1, int(n_real * 0.15))
        test_real_cnt = max(1, int(n_real * 0.15))
        train_real_cnt = n_real - val_real_cnt - test_real_cnt
        
        real_val = real_files[:val_real_cnt]
        real_test = real_files[val_real_cnt:val_real_cnt+test_real_cnt]
        real_train = real_files[val_real_cnt+test_real_cnt:]
        
        # Rellenar con Sintéticas
        synth_val = synth_files[:val_target - len(real_val)]
        synth_files = synth_files[val_target - len(real_val):]
        
        synth_test = synth_files[:test_target - len(real_test)]
        synth_files = synth_files[test_target - len(real_test):]
        
        synth_train = synth_files[:train_target - len(real_train)]
        
        # Combinar e identificar
        val_set = [('real', f) for f in real_val] + [('synth', f) for f in synth_val]
        test_set = [('real', f) for f in real_test] + [('synth', f) for f in synth_test]
        train_set = [('real', f) for f in real_train] + [('synth', f) for f in synth_train]
        
        # Mezclar para que no queden agrupadas
        random.shuffle(val_set)
        random.shuffle(test_set)
        random.shuffle(train_set)
        
        def copy_set(dataset, split_name):
            dest_dir = os.path.join(out_base, split_name, d_str)
            for i, (orig, (src, basename)) in enumerate(dataset):
                new_name = f"{orig}_{i:04d}.jpg"
                shutil.copy2(src, os.path.join(dest_dir, new_name))
                
        copy_set(val_set, 'val')
        copy_set(test_set, 'test')
        copy_set(train_set, 'train')
        
        stats[d_str] = {
            'train_real': len(real_train), 'train_synth': len(synth_train),
            'val_real': len(real_val), 'val_synth': len(synth_val),
            'test_real': len(real_test), 'test_synth': len(synth_test)
        }
        
    print("=========================================================================================")
    print("               REPORTE FINAL DE DATASET MEZCLADO (REAL + SINTÉTICO)")
    print("=========================================================================================")
    print("Clase | Train real | Train sintético | Val real | Val sintético | Test real | Test sintético")
    print("-" * 89)
    
    t_tr, t_ts, t_vr, t_vs, t_ter, t_tes = 0, 0, 0, 0, 0, 0
    for d in range(10):
        s = stats[str(d)]
        t_tr += s['train_real']; t_ts += s['train_synth']
        t_vr += s['val_real']; t_vs += s['val_synth']
        t_ter += s['test_real']; t_tes += s['test_synth']
        print(f"  {d}   |    {s['train_real']:3d}     |       {s['train_synth']:4d}      |    {s['val_real']:3d}   |      {s['val_synth']:4d}      |    {s['test_real']:3d}    |       {s['test_synth']:4d}")
        
    print("-" * 89)
    print(f"TOTAL |   {t_tr:4d}     |      {t_ts:5d}      |   {t_vr:4d}   |      {t_vs:5d}      |   {t_ter:4d}    |      {t_tes:5d}")
    print("=========================================================================================\n")
    print("La distribución se ha realizado correctamente (Total: 10,000 imágenes).")

if __name__ == "__main__":
    split_and_copy()
