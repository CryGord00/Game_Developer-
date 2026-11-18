# GameBranceEscape

Proyek **UTS dan UAS Game Development** yang dibangun menggunakan **Unity (C#)**. Game ini menghadirkan eksplorasi 3D dengan sudut pandang *third-person*, interaksi objek lingkungan (pintu, laci terkunci, sakelar lampu), sistem inventaris, serta manajemen kesehatan pemain dan alur menang/kalah.

---

## 🛠️ Teknologi & Spesifikasi

- **Game Engine:** Unity `2022.3.62f2` (LTS)
- **Bahasa Pemrograman:** C#
- **Package Utama:**
  - Unity Input System (`com.unity.inputsystem` `1.14.2`)
  - TextMesh Pro (`com.unity.textmeshpro` `3.0.7`)
  - Unity UI (`com.unity.ugui` `1.0.0`)
  - Timeline (`com.unity.timeline` `1.7.7`)
  - Visual Scripting (`com.unity.visualscripting` `1.9.4`)

---

## ✨ Fitur Utama

- **Pergerakan & Kamera Third-Person**
  - Pergerakan karakter berbasis `CharacterController` dengan dukungan animasi berjalan (`HeroMovement.cs`).
  - Kamera orbit dengan pergerakan halus, kontrol mouse, serta deteksi tabrakan (*collision*) agar kamera tidak menembus dinding (`ThirdPersonCamera.cs`).
- **Sistem Inventaris & Item**
  - Penyimpanan item berbasis slot (`Inventory.cs`, `InventoryUI.cs`, `SlotUI.cs`) dengan dukungan *drag-and-drop* dan item yang dapat ditumpuk (*stackable*).
  - Data item fleksibel menggunakan `ScriptableObject` (`ItemData.cs`), mendukung item habis pakai (*consumable*) seperti pemulih HP.
  - Tooltip otomatis yang menampilkan nama dan deskripsi item saat kursor diarahkan ke slot (`TooltipUI` di `Tooltipui.cs`).
- **Interaksi Lingkungan**
  - **Pintu Interaktif:** Membuka dan menutup pintu di sekitar pemain (`PlayerDoorInteraction.cs`, `Door.cs`).
  - **Laci Geser & Kunci:** Laci dapat dibuka/ditutup dan mendukung mekanik terkunci yang membutuhkan item kunci tertentu (`SlidingDrawer.cs`).
  - **Sakelar Lampu:** Menyalakan dan mematikan lampu ruangan dalam jarak interaksi (`ToggleLight.cs`).
  - **Prompt Interaksi Dinamis:** Menampilkan petunjuk teks di layar saat berada dekat objek interaktif (`InteractionPrompt.cs`).
- **Kesehatan Pemain & Alur Permainan**
  - Sistem HP pemain dengan integrasi UI `Slider` dan `TMP_Text`, serta penggunaan item penyembuh dari inventaris (`PlayerHealth.cs`).
  - Pengelolaan kondisi **Menang (Win)**, **Kalah (Lose)**, **Restart**, dan kembali ke **Main Menu** (`GameFlow.cs`).
- **Unity Editor Tools**
  - Utilitas editor di `Assets/Editor/` (`IconGenerator.cs`, `InteractionPromptBuilder.cs`, `InventoryUIBuilder.cs`) untuk membantu pembuatan ikon dan penyusunan UI secara cepat di Unity Editor.

---

## 🎮 Kontrol Permainan

| Tombol | Aksi |
| :--- | :--- |
| `W` `A` `S` `D` / `Panah` | Menggerakkan karakter |
| `Mouse` | Mengarahkan kamera *third-person* |
| `E` | Mengambil item / berinteraksi dengan pintu & laci |
| `Q` | Mengambil / berinteraksi dengan `CollectibleItem` |
| `F` | Menyalakan / mematikan lampu |
| `I` | Membuka / menutup panel Inventaris |
| `H` / `K` | *(Mode Testing)* Menambah (+10) / mengurangi (-10) HP pemain |

---

## 📁 Struktur Proyek

```text
Game_Developer-/
├── Assets/
│   ├── Editor/                         # Script bantu Unity Editor (UI & Icon Builder)
│   ├── Prefabs/                        # Prefab objek game
│   ├── Scenes/                         # Scene utama proyek (SampleScene.unity)
│   ├── Scripts/                        # Seluruh script gameplay C#
│   ├── Brick Project Studio/           # Aset lingkungan apartemen & interaksi dasar
│   ├── CRT_&_Slimline_Monitors_Pack/   # Aset monitor CRT & slimline
│   ├── Gabies_Assets/                  # Aset kunci
│   ├── ToonyTinyPeople/                # Aset karakter 3D
│   ├── VNB - Office Set/               # Aset furnitur kantor
│   └── TextMesh Pro/                   # Aset & contoh TextMesh Pro
├── Packages/
│   ├── manifest.json                   # Daftar dependensi package Unity
│   └── packages-lock.json
└── ProjectSettings/                    # Konfigurasi proyek & versi Unity
```

---

## 🚀 Cara Menjalankan Proyek

1. **Clone repositori ini:**
   ```bash
   git clone https://github.com/CryGord00/Game_Developer-.git
   ```
2. Buka **Unity Hub**, lalu pilih **Add project from disk** dan arahkan ke folder `Game_Developer-`.
3. Pastikan proyek dibuka menggunakan **Unity 2022.3.62f2** (atau versi 2022.3 LTS yang kompatibel).
4. Buka scene utama pada `Assets/Scenes/SampleScene.unity`.
5. Tekan tombol **Play** pada Unity Editor untuk mulai mencoba permainan.
