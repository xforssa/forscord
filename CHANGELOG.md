# Değişiklik Günlüğü

Bu dosya, forscord'un [Vencord](https://github.com/Vendicated/Vencord) 1.15.23 sürümünden
bu yana yaptığı değişiklikleri tarihleriyle kaydeder. GNU GPL 3. sürüm, madde 5(a)
uyarınca değiştirilmiş bir çalışmanın değişiklikleri ve tarihleri belirtilmek zorundadır;
bu dosya ve [NOTICE.txt](NOTICE.txt) bu amaçla tutulur. Dosya düzeyindeki ayrıntılar git
geçmişindedir.

Biçim [Keep a Changelog](https://keepachangelog.com/tr/) düzenine benzer. Tarihler
`YYYY-AA-GG` biçimindedir.

## [1.15.23] - 2026-12-26

İlk forscord sürümü. Temel alınan Vencord sürümü: 1.15.23
(commit `39263b01c71bc93d0c31dab5df4d28dfc99f29aa`, 2026-12-24).

### Eklendi

- 2026-12-26 — **Windows kurulum sihirbazı** (`installer/`, çıktı: `dist/forscord-Setup.exe`):
  Türkçe arayüzlü, WPF/.NET Framework 4.8 tabanlı tek dosyalık sihirbaz. Discord Stable,
  Canary ve PTB sürümlerini bulur; kurulum, güncelleme, onarım ve kaldırma yapar; Discord'un
  özgün `app.asar` dosyasını yedekler ve kaldırmada bayt bayt aynı geri yükler; Phoenix
  dağıtımını yönetir; yönetici izni yalnızca gerektiğinde ister. Derleme betikleri:
  `installer/build-installer.ps1` ve `installer/build-installer.cmd`.
- 2026-12-26 — **Hakkında bölümü**: ayarlardaki "Hakkında" bölümü ve `about.html` sayfası,
  forscord'un Vencord'u temel alan bağımsız bir proje olduğunu, resmî Vencord ürünü
  olmadığını ve Discord Inc. ile bağlantısı bulunmadığını belirtir; telif sahiplerini, GPL
  lisansını, garanti verilmediğini ve (adres biliniyorsa) kaynak kodu bağlantısını gösterir.
- 2026-12-26 — **Eklenti görünen adları** (`src/utils/pluginNames.ts`): 189 eklentinin
  arayüzde görünen adı ve etiketleri Türkçeleştirildi. Dahili `name` alanları, ayar
  anahtarları ve yama eşleştirmeleri uyumluluk için değiştirilmedi.
- 2026-12-26 — **Depo adresi mekanizması** (`scripts/build/common.mjs`): kaynak kodu
  bağlantısı derleme sırasında `forscord_repo`, `VENCORD_REMOTE` ortam değişkeninden ya da
  git `origin` adresinden okunur; adres bilinmiyorsa ilgili düğmeler gizlenir (uydurma adres
  kullanılmaz). Kurulum sihirbazı için `-Repo` ve `-Release` seçenekleri eklendi.
- 2026-12-26 — **Eski kurulumdan geçiş** (`installer/Core/Legacy.cs`): projenin önceki
  adıyla yapılmış kurulumları algılar; ayarları ve temaları taşır, yedekleri devralır ve
  artık kullanılmayan dosyaları temizler.
- 2026-12-26 — Eklenti README dosyalarındaki ekran görüntüleri ve videolar (79 dosya, yaklaşık
  13 MB), Vencord'un barındırdığı adreslere bağımlı kalmamak için `docs/plugin-media/` klasörüne
  kopyalandı ve README bağlantıları göreli yola çevrildi (içerikleri değiştirilmedi).
- 2026-12-26 — `NOTICE.txt` ve `CHANGELOG.md` eklendi; kurulum sihirbazı kaynaklarına SPDX
  lisans başlıkları eklendi; forscord'a özgü yeni dosyalara
  "Copyright (c) 2026 forscord contributors" başlığı eklendi.

### Değişti

- 2026-12-26 — **Yeniden adlandırma**: proje `forscord` olarak adlandırıldı (marka her yerde
  küçük harfle yazılır). `package.json`, tarayıcı eklentisi bildirimleri, userscript başlığı,
  README ve CONTRIBUTING güncellendi. Veri klasörleri `forscord` adını kullanır.
- 2026-12-26 — **Türkçeleştirme**: ayarlar, sekmeler, diyaloglar, bildirimler, uyarılar,
  hata iletileri, komut açıklamaları, güncelleyici metinleri, yer tutucular ve erişilebilirlik
  etiketleri çevrildi. Yaklaşık 170 yerleşik eklentinin açıklamaları, ayarları ve çalışma
  zamanı metinleri çevrildi; 296 eklenti ayarının başlığı Türkçeleştirildi; 62 eklenti
  `README.md` dosyası Türkçeye çevrildi.
- 2026-12-26 — Güncelleyici varsayılan olarak **kapalı** derlenir (`--enable-updater` ile
  açılır). forscord'un güncellemesi yeni bir kurulum sihirbazı çalıştırmaktır.
- 2026-12-26 — Tarayıcı eklentisi ve userscript üst verisinde yazar bilgisi
  "forscord katkıda bulunanları (Vencord: Vendicated ve katkıda bulunanlar)" olarak
  güncellendi; sabit proje adresi kaldırıldı, depo adresi biliniyorsa derleme sırasında eklenir.
- 2026-12-26 — `src/main/themes/index.ts` dosyasına Apache-2.0 madde 4(b) uyarınca değişiklik
  bildirimi eklendi (varsayılan metinler Türkçeleştirildi).
- 2026-12-26 — Logo, proje sahibinin sağladığı görselden yalnızca yeniden boyutlandırılarak
  üretildi; tasarım, renk ve oran değiştirilmedi.

### Kaldırıldı

- 2026-12-26 — `.github/` altındaki Vencord'a özgü iş akışları (sürüm yayınlama, Codeberg
  yansısı, eklenti raporlama, npm yayınlama, tarayıcı mağazası yayınlama, kötü amaçlı
  yazılım koruması) ve forscord'a ait olmayan topluluk/Discord sunucusu bağlantıları kaldırıldı.
  Yalnızca test iş akışı korundu; sorun ve çekme isteği şablonları Türkçeleştirildi.
- 2026-12-26 — Yayın paketinden kişisel bilgi içeren dosya adları (kurulum sihirbazındaki
  kaynak logo dosyası yeniden adlandırıldı) ve gereksiz dosyalar çıkarıldı.

### Değişmeyenler

- Vencord'dan gelen tüm telif ve lisans bildirimleri (`LICENSE`, dosya başlıkları, SPDX
  satırları, git geçmişindeki yazar bilgileri) olduğu gibi korunmuştur.
- Dahili adlar (`window.Vencord`, `VencordNative`, `VENCORD_*` ortam değişkenleri, IPC
  olay adları, eklenti `name` alanları, depolama anahtarları) uyumluluk için değiştirilmemiştir.

## Vencord 1.15.23 öncesi

Vencord'un kendi sürüm geçmişi için bkz. <https://github.com/Vendicated/Vencord/releases>.
Bu depodaki git geçmişi, Vencord'un commit geçmişini (yazar bilgileriyle birlikte) içerir.
