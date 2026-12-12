# HALF-SEEN — Teksturalar və şriftlər (yükləmə siyahısı)

Bütün teksturalar **ambientCG** saytındandır: pulsuzdur, qeydiyyat tələb etmir.
Hər link birbaşa **2K-JPG ZIP** faylını yükləyir. Linkə klikləmək kifayətdir.

---

## 1. Əsas 9 tekstura (mütləq)

| # | Unity qovluğu | Seçim | Niyə | Birbaşa yükləmə (2K-JPG) | Ehtiyat variant |
| --- | --- | --- | --- | --- | --- |
| 1 | `MarbleFloor` | **Marble012** | Ağ-boz, damarlı, cilalı mərmər. Bank zalının döşəməsi | https://ambientcg.com/get?file=Marble012_2K-JPG.zip | https://ambientcg.com/get?file=Marble021_2K-JPG.zip |
| 2 | `MarbleDark` | **Marble016** | Qara, parlaq mərmər. Döşəmə zolaqları, piştaxta üstü | https://ambientcg.com/get?file=Marble016_2K-JPG.zip | https://ambientcg.com/get?file=Marble006_2K-JPG.zip |
| 3 | `Plaster` | **Plaster002** | Təmiz ağ suvaq. Bank zalının divarları | https://ambientcg.com/get?file=Plaster002_2K-JPG.zip | https://ambientcg.com/get?file=Plaster003_2K-JPG.zip |
| 4 | `WoodDark` | **Wood051** | Tünd "espresso" rəngli cilalı taxta. Kassa piştaxtaları, divar panelləri | https://ambientcg.com/get?file=Wood051_2K-JPG.zip | https://ambientcg.com/get?file=Wood027_2K-JPG.zip |
| 5 | `ConcreteFloor` | **Concrete048** | Hamar, boz sənaye betonu. Dəhliz döşəməsi | https://ambientcg.com/get?file=Concrete048_2K-JPG.zip | https://ambientcg.com/get?file=Concrete047A_2K-JPG.zip |
| 6 | `ConcreteWall` | **Concrete046** | Hamar boz beton divar. Dəhliz divarları | https://ambientcg.com/get?file=Concrete046_2K-JPG.zip | https://ambientcg.com/get?file=Concrete036_2K-JPG.zip |
| 7 | `SteelBrushed` | **Metal009** | Fırçalanmış, cızıqlı gümüşü polad. Xəzinə qapısı, seyf qutuları | https://ambientcg.com/get?file=Metal009_2K-JPG.zip | https://ambientcg.com/get?file=MetalPlates001_2K-JPG.zip |
| 8 | `SteelPainted` | **Metal027** | Qara toz-boyalı polad. Çərçivələr, kod paneli, kabel tavaları | https://ambientcg.com/get?file=Metal027_2K-JPG.zip | https://ambientcg.com/get?file=PaintedMetal012_2K-JPG.zip |
| 9 | `DiamondPlate` | **DiamondPlate008A** | Sənaye tipli çıxıntılı polad döşəmə. Xəzinə və lift döşəməsi | https://ambientcg.com/get?file=DiamondPlate008A_2K-JPG.zip | https://ambientcg.com/get?file=DiamondPlate001_2K-JPG.zip |

Bir variant xoşuna gəlməsə, ehtiyat variantı yüklə və **eyni qovluğa** qoy.

---

## 2. Bonus (vaxt varsa)

| Unity qovluğu | Seçim | Niyə | Birbaşa yükləmə |
| --- | --- | --- | --- |
| `HazardStripes` | **PaintedMetal016** | Sarı zolaqlı, köhnəlmiş boyalı metal. Lift üçün real görünüş | https://ambientcg.com/get?file=PaintedMetal016_2K-JPG.zip |
| `SteelPlates` | **MetalPlates001** | Polad lövhələr. Xəzinə divarları üçün | https://ambientcg.com/get?file=MetalPlates001_2K-JPG.zip |

Bonusları qoysan, Claude Code-a bu cümləni yaz:

```
I added Textures/HazardStripes and Textures/SteelPlates. Use HazardStripes instead of the procedural stripe texture for M_HazardStripes, and use SteelPlates on the vault walls behind the safe-deposit boxes.
```

---

## 3. Şriftlər

| Unity qovluğu | Şrift | Harada | Link |
| --- | --- | --- | --- |
| `Fonts` | **Cinzel** | Başlıqlar, bank lövhələri, "HALF-SEEN" loqosu | https://fonts.google.com/specimen/Cinzel |
| `Fonts` | **Inter** | HUD, düymələr, bütün UI mətnləri | https://fonts.google.com/specimen/Inter |

Google Fonts səhifəsində **"Get font" → "Download all"** bas. ZIP-dən yalnız `.ttf` fayllarını götür:
- Cinzel: `Cinzel-Regular.ttf`, `Cinzel-Bold.ttf` (statik qovluqdan)
- Inter: `Inter-Regular.ttf`, `Inter-SemiBold.ttf`, `Inter-Bold.ttf` (statik qovluqdan)

---

## 4. Faylları necə yerləşdirmək (addım-addım)

1. Unity-ni **bağla**.
2. Layihə qovluğunda bu qovluqları yarat:
   ```
   Assets/_HalfSeen/Textures/MarbleFloor
   Assets/_HalfSeen/Textures/MarbleDark
   Assets/_HalfSeen/Textures/Plaster
   Assets/_HalfSeen/Textures/WoodDark
   Assets/_HalfSeen/Textures/ConcreteFloor
   Assets/_HalfSeen/Textures/ConcreteWall
   Assets/_HalfSeen/Textures/SteelBrushed
   Assets/_HalfSeen/Textures/SteelPainted
   Assets/_HalfSeen/Textures/DiamondPlate
   Assets/_HalfSeen/Fonts
   ```
   Əgər layihədə qovluq adı `_HalfSeen` deyilsə (məsələn `_Schism`), həmin qovluğun içində yarat.
3. Hər ZIP-i aç və **yalnız bu `.jpg` fayllarını** uyğun qovluğa köçür:
   - `..._Color.jpg`
   - `..._NormalGL.jpg`
   - `..._Roughness.jpg`
   - `..._AmbientOcclusion.jpg` (varsa)
   - `..._Metalness.jpg` (varsa, metallarda olur)
4. **Köçürmə:** `NormalDX`, `Displacement`, `.mtlx`, `.usdc`, `.usda` və önizləmə `.png` faylları lazım deyil.
5. Şrift `.ttf` fayllarını `Fonts` qovluğuna qoy.
6. Unity-ni aç, import bitsin (bir neçə dəqiqə çəkə bilər).
7. Claude Code-da dizayn prompt-unu ver, o, `D0` mərhələsində qovluqları yoxlayıb nəyin çatmadığını deyəcək.

---

## 5. Tez yoxlama siyahısı

- [ ] 9 tekstura qovluğu yaradıldı və hər birində ən azı `Color`, `NormalGL`, `Roughness` var
- [ ] Cinzel və Inter `.ttf` faylları `Fonts` qovluğundadır
- [ ] Unity import bitdi, Console-da qırmızı xəta yoxdur
- [ ] Claude Code-a `Docs/DESIGN_PROMPT.md` verildi
