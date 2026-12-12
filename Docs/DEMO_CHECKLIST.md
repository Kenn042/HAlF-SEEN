# HALF-SEEN — Demo Checklist

Bu sənəd demo gününə hazırlıq üçündür. Hər bölməni ardıcıl yerinə yetirin, bitən bəndin qarşısına ✔ qoyun.

---

## 0. Build-i hazırlamaq (Unity olan kompüterdə)

1. Unity-də `Assets/_HalfSeen/Config/BalanceConfig` faylını açın.
   - `demoMode` = **✔ açıq**. Bu rejimdə brifinq 20 saniyə, heist 3 dəqiqə çəkir və 1 oyunçu ilə də START basmaq olur.
   - `forceTraitorForDemo` = **Prism**. Ssenari bunun üzərində qurulub: PRISM lazer haqqında yalan deyir.
   - `replayEnabled` = **✔ açıq**.
2. Menyudan **Tools › HALF-SEEN › Build Windows** seçin. Nəticə `Builds/HALF-SEEN/` qovluğunda olacaq, təxminən 100 MB.
3. ⚠ BalanceConfig-də hər dəyişiklikdən sonra build-i **yenidən** almaq lazımdır. Dəyərlər build-in içinə yazılır.
4. `HALF-SEEN_BackUpThisFolder_ButDontShipItWithYourGame` qovluğunu **köçürməyin**.

---

## 1. Bir gün əvvəl

- [ ] Build-i USB ilə **3 noutbukun hamısına** köçürün. `HALF-SEEN.exe`-ni hər birində bir dəfə açıb bağlayın.
- [ ] **Firewall.** İlk dəfə **HOST** basanda Windows icazə soruşur. **Private və Public şəbəkələrin ikisini də** seçib "Allow access" basın.
  Pəncərə çıxmasa, PowerShell-i administrator kimi açıb bu əmri işə salın:
  ```powershell
  netsh advfirewall firewall add rule name="HALF-SEEN" dir=in action=allow protocol=UDP localport=7770
  ```
- [ ] Bir tam raundu **jam-in Wi-Fi-ında** sınayın.
- [ ] Bir tam raundu **telefon hotspot-unda** da sınayın. Bəzi ictimai Wi-Fi-lar kompüterlərin bir-birini görməsinə icazə vermir, hotspot isə adətən işləyir.
- [ ] Hər noutbuku **100%-ə qədər** doldurun. Adapterləri və uzadıcını da götürün.
- [ ] Hər noutbuk üçün **siçan** götürün. Touchpad ilə oynamaq çətindir.
- [ ] Səs üçün qulaqlıq və ya dinamik götürün. Lazer, siqnal və lift səsləri hekayənin bir hissəsidir.
- [ ] Ehtiyat üçün **OBS videosunu** çəkin: 3 dəqiqəlik tam raund replay ilə birlikdə. Videonu bir noutbukda və bir fləşkada saxlayın. Bunu yalnız komanda edə bilər.
- [ ] Skrinşotları və pitch slaydlarını bir fləşkaya yığın (Plan C üçün). Hazır skrinşotlar `Docs/ui/` və `Docs/phase6`–`phase10` qovluqlarındadır.

---

## 2. Demodan 30 dəqiqə əvvəl

- [ ] 3 noutbuku eyni şəbəkəyə qoşun: Wi-Fi və ya hotspot.
- [ ] Host noutbukda `HALF-SEEN.exe` → **HOST** basın. Ekranda görünən IP-ni (**Your IP: 192.168.x.x**) **kağıza yazın**.
- [ ] Digər iki noutbukda həmin IP-ni yazıb **JOIN** basın. Lobbidə 3 oyunçu görünməlidir.
- [ ] Host **START** basır. Bir **test raundu** oynayın: brifinq → heist → səsvermə → nəticə → **WATCH REPLAY** → **SKIP**. Hamı lobbiyə qayıtmalıdır.
- [ ] Hostda **F9** basın. Gizli demo paneli FPS, ping, rolları və xaini göstərir. Panel yalnız hostda və yalnız `demoMode` açıq olanda işləyir. FPS 30-dan aşağıdırsa, digər proqramları bağlayın.
- [ ] Pəncərə ekrana sığmırsa, **F11** basın (tam ekran).
- [ ] Səsi yoxlayın.
- [ ] Oyunu **lobbidə** saxlayın. Növbəti START birbaşa demo olacaq.

---

## 3. 3 dəqiqəlik canlı demo ssenarisi

**Rollar:** münsif **ATLAS** olur (kor daşıyıcı). İki komanda üzvü **PRISM** və **CIPHER** olur. `forceTraitorForDemo = Prism` olduğu üçün PRISM gizli xaindir, amma bunu yalnız PRISM-in özü bilir.

⚠ **Rollar təsadüfi paylanır.** Münsifin ATLAS olması zəmanətli deyil. Brifinqdə münsifə başqa rol düşsə, noutbukları yerində dəyişin. Rol kompüterə bağlıdır, insana yox. Brifinq 20 saniyədir, buna vaxt çatır.

| Vaxt | Nə olur | Kim nə deyir |
| --- | --- | --- |
| 0:00 – 0:20 | **Pitch.** "Hər kəs yarısını görür. Kimsə yalan deyir." | Aparıcı. Hələ START basılmayıb. |
| 0:20 – 0:40 | Host **START** basır → **brifinq** (20 s). Münsif ATLAS kartını oxuyur: "Heç nə görmürsən, yalnız sən qəniməti daşıya bilərsən." | Aparıcı idarəetməni izah edir: WASD, siçan, **E** (götür / yerə qoy / liftə min). |
| 0:40 – 1:00 | **Heist başlayır.** CIPHER divardakı kodu oxuyur və panelə yazır, kassa qapısı açılır. Səhv kod siqnal verir və vaxtdan 45 s gedir. | CIPHER: "Kod 4-7-1-9, qapı açıldı." |
| 1:00 – 1:50 | ATLAS qəniməti götürür (**E**) və lazer zalından keçir. PRISM lazerləri görür, amma **xain olduğu üçün** hərəkət edən lazer haqqında **susur və ya yalan deyir**. Lazer qəniməti vurur: qığılcım, səs, HUD-da dəyər düşür. | PRISM: "Düz get, təmizdir!" (yalan) |
| 1:50 – 2:10 | ATLAS sarı **lift** meydançasına çatır və **E** basır, heist bitir. | — |
| 2:10 – 2:30 | **Səsvermə.** Hər kəs bir nəfərə və ya "There was no traitor" düyməsinə səs verir. | Aparıcı münsifdən soruşur: "Kimə inanırsınız?" |
| 2:30 – 3:00 | **Nəticə** ekranı (məsələn HIDDEN AGENT və ya CLEAN HEIST) → host **WATCH REPLAY** basır. Ekran 3 yerə bölünür: **PRISM-in bölməsində lazer görünür**, ATLAS-ınkında yox. Zaman zolağında "LASER HIT" işarəsi var. | Aparıcı: "Bax, PRISM lazeri görürdü, amma 'təmizdir' dedi." |

**Məsləhətlər:**
- Heist 3 dəqiqəyə qədərdir, ancaq demo üçün ~1 dəqiqə kifayətdir. Komanda üzvləri ATLAS-ı yolda tez istiqamətləndirsin.
- Lazer **PRISM ping** (**Q**) ilə hamıya 3 saniyəlik görünür. Xain olan PRISM demoda pingdən istifadə **etməsin**, yoxsa yalan açılır.
- Qəniməti yerə qoymaq lazım olsa, əvvəl **aşağı baxın**, sonra **E** basın. Belə edəndə yumşaq düşür.

---

## 4. Plan B

- **Şəbəkə işləmir** (JOIN olmur, "Could not connect"):
  1. Hotspot-a keçin.
  2. Firewall əmrini yenidən işə salın (bölmə 1).
  3. Yenə də işləmirsə, **OBS videosunu** göstərin və üstündən danışın.
- **Bir noutbuk sıradan çıxdı:** `demoMode`-da 2 oyunçu ilə START basmaq olur. 2 oyunçu ATLAS + PRISM və ya ATLAS + CIPHER olur. Üçüncü rolu sözlə izah edin. Səsvermədə yalnız qalan oyunçular iştirak edir.
- **Host bağlandı:** hamı "Connection lost" yazısı ilə ana menyuya qayıdır. Yenidən **HOST** basın; IP çox güman ki eyni qalacaq.

## 5. Plan C

Heç nə işləmirsə: **skrinşotları** (menyu, brifinq, HUD, səsvermə, nəticə, replay) və **pitch slaydlarını** göstərin. Oyunun ideyası, rollar və nəticə cədvəli slaydlarla izah olunur.

---

## 6. Məlum problemlər və onlardan necə qaçmaq

| Problem | Necə qaçmaq |
| --- | --- |
| 3 real noutbukda hələ **yoxlanılmayıb**. Avtomatik testlər bir kompüterdə 3 pəncərə ilə keçib. | Bölmə 1 və 2-dəki testləri **mütləq** edin. |
| Divara sürətlə qaçanda qənimət zədələnir. | ATLAS yavaş getsin. Yerə qoymaq üçün əvvəl aşağı baxsın. |
| Replay-də, CIPHER-dən başqa kompüterlərdə CIPHER bölməsində divar kodu görünmür. Kod yalnız CIPHER-ə göndərilir. | Replay-i **CIPHER-in noutbukunda** və ya proyektora qoşulmuş noutbukda göstərin; kod orada görünür. Hekayə üçün PRISM bölməsi kifayətdir. |
| Replay host-un gördüyünə əsaslanır. Uzaq oyunçular ~0.1 s gecikə bilər. | Fərq gözlə görünmür; problem deyil. |
| START-dan sonra qoşulmaq olmur ("That game has already started"). | Hamı lobbidə qoşulsun, sonra START basılsın. |
| Raund ortasında bir oyunçu çıxsa, raund davam edir və səsvermə 30 s gözləyir. | Wi-Fi-ı sabit saxlayın. Noutbuklar yuxu rejiminə keçməsin. |
| Siçan pəncərədə "ilişib qalır" və ya kursor görünmür. | Pəncərəyə bir dəfə klikləyin. **Esc** kursoru buraxır. |
| Pəncərə (1920×1080) kiçik ekrana sığmır. | **F11** (tam ekran). |
| Səslər kodla yaradılıb, sadədir. | Lazımdırsa, `.wav` faylları sonra əlavə oluna bilər. |
| Rolu dəyişən F2 düyməsi yalnız dev build-də işləyir. | Demoda rol uyğun gəlməsə, noutbukları dəyişin (bölmə 3). |

---

## 7. İdarəetmə (münsifə göstərmək üçün)

- **WASD**: hərəkət · **siçan**: baxmaq · **Shift**: qaçmaq · **Ctrl**: əyilmək
- **E**: qəniməti götür / yerə qoy, liftə min (ATLAS); kod panelini istifadə et
- **Q**: Laser Ping (yalnız PRISM)
- **F11**: tam ekran · **F9**: gizli demo paneli (yalnız host, demoMode)
