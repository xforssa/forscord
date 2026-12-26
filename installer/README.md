# forscord Kurulum Sihirbazı

`dist\forscord-Setup.exe` dosyasını üreten Windows kurulum sihirbazının kaynak kodu. WPF ve .NET Framework 4.8 hedeflidir; Windows 10/11'de ek çalışma zamanı gerektirmez ve tek bir exe üretir.

## Derleme

```powershell
powershell -ExecutionPolicy Bypass -File installer\build-installer.ps1
```

Betik sırasıyla şunları yapar:

1. forscord'u üretim kipinde derler (`pnpm build --standalone`). Zaten derlediyseniz `-SkipAppBuild` ile atlanır.
2. `Assets\forscord.ico` yoksa `Assets\logo-source.png` dosyasından çok çözünürlüklü ICO üretir (Python 3 + Pillow gerekir). Logo yalnızca yeniden ölçeklenir; tasarımı, rengi ve oranı değiştirilmez.
3. .NET SDK yoksa kullanıcı dizinine (`%LOCALAPPDATA%\forscord-build\dotnet`) resmî `dotnet-install.ps1` ile kurar. Yönetici izni gerekmez.
4. `patcher.js`, `preload.js`, `renderer.js`, `renderer.css`, lisans dosyaları ve bir SHA-256 listesinden oluşan yük paketini hazırlayıp exe'nin içine gömer.
5. Sihirbazı derleyip `dist\forscord-Setup.exe` olarak yazar ve `ProductName`, `FileDescription`, `OriginalFilename` değerlerini doğrular.

### Kaynak kodu adresi ve yayın derlemesi

Sihirbazın lisans ekranı ve kurulan `NOTICE.txt` dosyası, GPL-3.0 madde 6 uyarınca karşılık gelen kaynak kodunun adresini gösterir. Adres **uydurulmaz**; şu sırayla aranır: `-Repo sahip/depo` parametresi, `forscord_repo` ortam değişkeni, `git remote get-url origin`. Hiçbiri yoksa betik uyarı verir ve sihirbaz "kaynak kodu adresi tanımlı değil" notuyla derlenir (yalnızca yerel deneme içindir).

Dağıtım için derleme yaparken adres zorunludur:

```powershell
powershell -ExecutionPolicy Bypass -File installer\build-installer.ps1 -Release -Repo sahip/depo
```

`-Release`, adres bulunamazsa veya `-SkipAppBuild` ile birlikte kullanılırsa hata verir (uygulama, adresle yeniden derlenmelidir).

Not: `-OutDir` ile çıktı klasörü değiştirilebilir. `pnpm build` komutu `dist\` içindeki diğer dosyaları yeniden yazar ancak `forscord-Setup.exe` dosyasını silmez.

## Sihirbaz ne yapar?

- `%LOCALAPPDATA%` altında Discord Stable, Canary ve PTB kurulumlarını bulur; en yeni `app-*` klasörünü kullanır.
- **Kurulum:** `forscord` dosyalarını `<konum>\dist` klasörüne açar (SHA-256 ile doğrular), Discord'un `app.asar` dosyasını `_app.asar` olarak yedekler ve yerine, `dist\patcher.js` dosyasını yükleyen küçük bir `app.asar` yazar.
- **Güncelle / Onar:** Aynı işlemi yeniden uygular; idempotenttir. Discord yeni bir `app-*` sürümüne geçtiyse yeni sürümü yamar.
- **Kaldır:** Tüm `app-*` klasörlerindeki forscord yamasını geri alır (`_app.asar` → `app.asar`, özgün dosya bayt bayt aynı olur), `forscord` dosyalarını, kısayolu ve kayıt defteri girdisini siler. Ayarlar yalnızca kullanıcı isterse silinir.
- **Phoenix:** Discord kökündeki `launcher_settings.toml` dosyasında `distribution = "phoenix"` varsa yedeği (`.forscord-yedek`) alınıp `"app"` yapılır; kaldırmada geri yüklenir. forscord ayrıca çalışma zamanında klasik istemciyi seçer.
- Discord çalışıyorsa önce nazikçe kapatılır, kapanmazsa sonlandırılır.
- Yönetici izni yalnızca gerektiğinde (örneğin yazma izni olmayan bir klasör seçildiğinde) ve kullanıcı onayıyla istenir; manifest `asInvoker`'dır.
- Windows uygulama listesine (`HKCU`, yönetici gerekmez), Başlat menüsüne ve kaldırıcıya (`forscord-Kaldir.exe`) kayıt yapar.

Yöntem, [Vencord/Installer](https://github.com/Vencord/Installer) (Copyright (c) 2023 Vendicated ve Vencord katkıda bulunanları, GPL-3.0) aracının çalışma biçiminden esinlenmiş ve C# ile yeniden yazılmıştır; Go kaynak kodu kopyalanmamıştır. Türev bir çalışma sayılabileceği için bu klasördeki dosyalar ihtiyatlı biçimde **GPL-3.0-only** (`SPDX-License-Identifier: GPL-3.0-only`) olarak lisanslanmıştır. Sihirbaza gömülen bildirim metni, deponun kökündeki [NOTICE.txt](../NOTICE.txt) dosyasıdır.

## Komut satırı ve test anahtarları

| Anahtar | Anlamı |
| --- | --- |
| `--sessiz --islem kur\|guncelle\|onar\|kaldir` | Arayüzsüz çalıştırır. Sonuç `--gunluk <dosya>` ile yazılır; çıkış kodu 0 = başarılı, 740 = yönetici izni gerekli |
| `--surum stable,canary,ptb` veya `hepsi` | Hedef Discord sürümleri |
| `--konum <klasör>` | Kurulum klasörü (varsayılan `%APPDATA%\forscord`) |
| `--kaldir` | Doğrudan kaldırma sayfasını açar (kaldırıcı bunu kullanır) |
| `--ayarlari-sil` | Kaldırırken ayarları da siler |
| `--discord-kok <klasör>` | Test: gerçek `%LOCALAPPDATA%` yerine sahte bir Discord ağacı kullanır |
| `--kayit-yok` | Test: kayıt defterine ve Başlat menüsüne dokunmaz |
| `--kayit-anahtari <alt anahtar>` / `--baslat-menusu <klasör>` | Test: kayıt girdisini ve kısayolu başka bir yere yazar |
| `--ayar-kok <klasör>` | Test: ayarların bulunduğu kök klasörü değiştirir |
| `--otomatik <klasör>` | Test: arayüzü kendi kendine gezer, her sayfanın ekran görüntüsünü klasöre yazar |

Gerçek Discord'a dokunmadan denemek için `%TEMP%` altında sahte bir ağaç oluşturun (`Discord\app-1.0.0\resources\app.asar` ve `Discord\Discord.exe`) ve `--discord-kok` ile `--kayit-yok` kullanın.

## Önceki adla yapılmış kurulumlardan geçiş

Proje adı "forscord" olmadan önceki bir sürümle kurulum yaptıysanız sihirbaz bunu otomatik tanır (`Core/Legacy.cs`):
Discord yaması yeni dosyalara yönlendirilir, ayarlar/temalar/eklenti verileri `%APPDATA%\forscord` altına taşınır, Phoenix yedeği devralınır
ve eski kayıt defteri girdisi, Başlat menüsü kısayolu ve eski dosyalar temizlenir. Seçmediğiniz bir Discord sürümü hâlâ eski yamayı kullanıyorsa
eski dosyalar silinmez; o sürümü de seçip kurulumu yenileyin. Eski ad, yalnızca bu işlem için kodda parçalı olarak yazılmıştır.

## Bilinen sınırlar

- `forscord-Setup.exe` dijital olarak imzalı değildir; Windows SmartScreen uyarı gösterebilir.
- Kurulum yöntemi, Discord'un `app.asar` yapısına bağlıdır. Discord bu yapıyı değiştirirse (ör. tamamen Phoenix'e geçerse) forscord çalışmaz.
