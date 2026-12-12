# HALF-SEEN — yeni kompüterdə işə salmaq

Bu sənəd layihəni başqa kompüterə köçürmək üçündür. Lazım olan hər şey GitHub-dadır.

## 1. Quraşdırılmalı proqramlar (bir dəfə)

| Proqram | Qeyd |
| --- | --- |
| **Git** | https://git-scm.com/download/win. Quraşdıranda "Git from the command line" seçili qalsın. Unity FishNet paketini git ilə yükləyir. |
| **Unity Hub** | https://unity.com/download |
| **Unity 6000.7.0f1** | Unity Hub › Installs › Install Editor. **Dəqiq bu versiya** olmalıdır. Modullardan yalnız "Windows Build Support (IL2CPP)" lazımdır, əgər təklif olunsa. |
| **Claude Code** (istəyə görə) | Claude desktop app, Code tabı. |

Unity-ni standart qovluğa (`C:\Program Files\Unity\Hub\Editor\...`) quraşdırmasanız, skriptlərə yolu göstərin:
```powershell
setx HALFSEEN_UNITY "D:\Unity\6000.7.0f1\Editor\Unity.exe"
```

## 2. Kodu götürmək

```powershell
git clone https://github.com/Kenn042/HAlF-SEEN.git C:\Dev\HALF-SEEN
```
GitHub giriş istəsə, brauzerdə `Kenn042` hesabı ilə daxil olun (repo private-dir).
Başqa hesabla girmək lazımdırsa, həmin hesabı repo › Settings › Collaborators-ə əlavə edin.

## 3. İlk dəfə qurmaq (təxminən 20–40 dəqiqə)

Unity bağlı olsun. PowerShell-də:
```powershell
cd C:\Dev\HALF-SEEN
powershell -ExecutionPolicy Bypass -File Tools\setup.ps1
```
Bu skript: paketləri yükləyir, səhnələri və art-ı qurur, işığı bake edir, testləri işlədir və
`Builds\HALF-SEEN-Dev\` build-ini alır. İlk dəfə shader-lər kompilyasiya olunduğu üçün uzun çəkir.

Sonra Unity Hub › **Add project from disk** › `C:\Dev\HALF-SEEN` seçin və açın.
Oynamaq üçün: `Assets/_HalfSeen/Scenes/Title.unity` › **Play**.

## 4. Claude Code ilə davam etmək

Claude Code-u `C:\Dev\HALF-SEEN` qovluğunda açın. `CLAUDE.md` avtomatik oxunur; o, Claude-a
`MASTER_PROMPT.md`, `PROGRESS.md` və `DESIGN_PROMPT.md`-ni göstərir. Sadəcə `davam` yazmaq kifayətdir.

## 5. Repoda olmayan şeylər (bilərəkdən)

- `Library/`, `Temp/`, `Logs/`, `Builds/`, `UserSettings/`: hər kompüterdə Unity özü yaradır.
- Teksturalar və şriftlər hələ heç yerdə yoxdur. Siyahı: `Docs/ASSETS_DOWNLOAD.md`.
  Qoyandan sonra `Tools > HALF-SEEN > Art > Build Materials` və `Build Fonts` işə salın.

## 6. İş bitəndə (hər iki kompüterdə)

```powershell
git add -A
git commit -m "..."
git push
```
O biri kompüterdə işə başlamazdan əvvəl:
```powershell
git pull
```
Eyni vaxtda iki kompüterdə eyni səhnə üzərində işləməyin: `.unity` faylları birləşdirilə bilmir.
