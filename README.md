# forscord

Türkçe arayüzlü, hafif ve kullanıcı dostu bir Discord istemci modu.

forscord, [Vencord](https://github.com/Vendicated/Vencord) projesini temel alan bir projedir ve **GPL-3.0-or-later** lisansıyla dağıtılır. Orijinal yazarların telif ve lisans bildirimleri korunmuştur. Ayrıntılar için [Hakkında](#hakkında) ve [Lisans](#lisans) bölümlerine bakın.

## Hakkında

forscord; **[Vencord](https://github.com/Vendicated/Vencord) projesini temel alan, bağımsız bir projedir.** Vencord'un 1.15.23 sürümünden (2026-12-24) çatallanmış, arayüzü Türkçeleştirilmiş ve Windows için bir kurulum sihirbazıyla birlikte sunulmaktadır.

-   forscord, Vencord'un resmî bir sürümü değildir; Vencord ekibi tarafından geliştirilmez, desteklenmez veya onaylanmaz. Sorunlarınızı Vencord ekibine değil, forscord'un kendi proje sayfasına bildirin.
-   forscord, Discord Inc. ile bağlantılı değildir.
-   Vencord'un yazarlarına ve tüm katkıda bulunanlara, bu işi mümkün kıldıkları için teşekkür ederiz.
-   Yaptığımız değişiklikler tarihleriyle [CHANGELOG.md](CHANGELOG.md) dosyasında, telif ve atıf bildirimleri [NOTICE.txt](NOTICE.txt) dosyasında yer alır.

## Özellikler

-   Kolay kurulum: Türkçe kurulum sihirbazı (`forscord-Setup.exe`)
-   Tamamen Türkçe arayüz: ayarlar, eklenti açıklamaları, bildirimler, uyarılar ve hata iletileri
-   150'den fazla yerleşik eklenti
-   Çok sayıda yerleşik eklentiye rağmen oldukça hafif
-   Tarayıcı desteği: eklenti veya UserScript olarak tarayıcınızda çalıştırın
-   Her Discord sürümüyle çalışır: Stable, Canary ve PTB
-   Özel CSS ve temalar: Yerleşik CSS düzenleyicisi, her CSS dosyasını (BetterDiscord temaları dahil) içe aktarma desteği
-   Gizlilik dostu: Discord'un analiz ve çökme raporlamasını kutudan çıktığı gibi engeller, telemetri içermez
-   Ayar eşitleme: Eklentilerinizi ve ayarlarınızı cihazlar arasında eşitleyin (isteğe bağlı)

## Kurulum ve kaldırma

### Kurulum sihirbazıyla (Windows)

Windows 10 veya 11 üzerinde `forscord-Setup.exe` dosyasını çalıştırın ve ekrandaki adımları izleyin. Sihirbaz; Discord Stable, Canary ve PTB sürümlerini otomatik bulur, kurulum, güncelleme, onarım ve kaldırma işlemlerini destekler.

Sihirbazı kendiniz derlemek için bkz. [installer/README.md](installer/README.md).

> `forscord-Setup.exe` dijital olarak imzalanmamıştır. Windows SmartScreen bir uyarı gösterebilir; kaynağından derlediğiniz dosyaya güvenmeniz yeterlidir.

### Kaynaktan derleme

Gereksinimler: [Node.js](https://nodejs.org) 22 veya üzeri, [Git](https://git-scm.com) ve [pnpm](https://pnpm.io).

```sh
git clone <bu deponun adresi> forscord
cd forscord
pnpm install --frozen-lockfile
pnpm build --standalone
```

Derleme çıktıları `dist/` klasörüne yazılır. Tarayıcı sürümü için `pnpm buildWeb` komutunu kullanın.

Derleme, güncelleyiciyi varsayılan olarak **kapalı** üretir; çünkü forscord'un güncellemesi yeni bir kurulum sihirbazı çalıştırmaktır. Güncelleyiciyi açmak için `--enable-updater` bayrağını ekleyin.

> `pnpm inject` ve `pnpm uninject` komutları orijinal Vencord kurulum aracını indirip çalıştırır. forscord'u kurmak için bunların yerine kurulum sihirbazını kullanın.

## Lisans

forscord özgür yazılımdır. Bu depodaki yazılım, Free Software Foundation tarafından yayımlanan **GNU Genel Kamu Lisansı'nın 3. sürümü veya (tercihinize bağlı olarak) daha sonraki herhangi bir sürümünün** koşulları altında dağıtılır (SPDX: `GPL-3.0-or-later`). Lisansın tam metni [LICENSE](LICENSE) dosyasındadır ve GPL'in gerektirdiği şekilde değiştirilmeden korunmuştur. Bu program **hiçbir garanti vermez**.

| Bileşen | Lisans |
| --- | --- |
| forscord uygulaması (`src/`, `scripts/`, `browser/`) ve Vencord'dan gelen kod | GPL-3.0-or-later |
| Kurulum sihirbazı (`installer/`) | GPL-3.0-only (Vencord Installer'ın yöntemine dayandığı için ihtiyatlı seçim) |
| `packages/discord-types` | LGPL-3.0-or-later |
| `src/api/DataStore`, `src/main/themes/index.ts` | Apache-2.0 (dosya başlığındaki bildirimle) |
| `src/main/utils/crxToZip.ts` | MPL-2.0 (dosya başlığındaki bildirimle) |

Telif sahipleri ve ayrıntılar için [NOTICE.txt](NOTICE.txt) dosyasına bakın. Bu projeyi değiştirip dağıtırsanız GPL'in koşullarına uymalı, değişikliklerinizi ve tarihlerini belirtmeli ve karşılık gelen kaynak kodunu sunmalısınız.

## Kaynak kodu ve yayın

Bu depo; uygulamanın tüm kaynak kodunu, kurulum sihirbazını (`installer/`) ve derleme betiklerini (`scripts/`, `installer/build-installer.ps1`) içerir. `forscord-Setup.exe`'nin karşılık gelen kaynak kodu budur (GPL-3.0 madde 6).

Uygulama içindeki "Kaynak Kodu" bağlantıları, derleme sırasında şu sırayla bulunan depo adresini kullanır: `forscord_repo` ortam değişkeni (`sahip/depo` biçiminde), `VENCORD_REMOTE` ortam değişkeni, git `origin` adresi. Adres bulunamazsa bağlantılar gizlenir; hiçbir zaman uydurma bir adres kullanılmaz.

Yayın sürümü derlerken depo adresi zorunludur:

```powershell
powershell -ExecutionPolicy Bypass -File installer\build-installer.ps1 -Release -Repo sahip/depo
```

## Değişiklikler

Vencord 1.15.23 üzerinden yaptığımız değişikliklerin tarihli listesi [CHANGELOG.md](CHANGELOG.md) dosyasındadır. Özet (hepsi 2026-12-26):

-   Proje forscord olarak adlandırıldı; arayüz, eklenti adları ve açıklamaları, ayar başlıkları, bildirimler ve eklenti README dosyaları Türkçeleştirildi.
-   Windows kurulum sihirbazı eklendi.
-   Güncelleyici varsayılan olarak kapatıldı; kaynak kodu bağlantıları forscord deposuna yönlendirilecek şekilde yapılandırıldı.
-   "Hakkında" bölümü, lisans bildirimleri, `NOTICE.txt` ve `CHANGELOG.md` eklendi.

## Orijinal proje ve teşekkürler

-   Orijinal proje: [Vencord](https://github.com/Vendicated/Vencord) — Copyright (c) 2022-2026 Vendicated ve katkıda bulunanlar (GPL-3.0-or-later)
-   Orijinal kurulum aracı: [Vencord/Installer](https://github.com/Vencord/Installer) — Copyright (c) 2023 Vendicated ve Vencord katkıda bulunanları (GPL-3.0). forscord kurulum sihirbazının Discord yama yöntemi bu aracın çalışma biçiminden esinlenmiştir; kod C# ile yeniden yazılmıştır.
-   Orijinal projenin [sponsorlarına](https://github.com/sponsors/Vendicated) ve tüm katkıda bulunanlara teşekkürler!

Bulut ayar eşitleme, rozetler ve bazı destek özellikleri hâlâ orijinal projenin hizmetlerini ve adreslerini kullanabilir; bu hizmetler Vencord ekibine aittir ve isteğe bağlıdır.

## Sorumluluk reddi

Discord, Discord Inc.'in ticari markasıdır ve yalnızca açıklayıcı olması için anılmıştır.
Anılması, Discord Inc. ile herhangi bir bağlantı veya onay anlamına gelmez.

<details>
<summary>forscord kullanmak Discord'un hizmet şartlarına aykırıdır</summary>

İstemci modifikasyonları Discord'un Hizmet Şartları'na aykırıdır.

Ancak Discord bu konuda büyük oranda kayıtsızdır ve istemci modları nedeniyle hesabı yasaklanan bilinen bir kullanıcı yoktur. Kötüye kullanım içeren eklentiler kullanmadığınız sürece genellikle sorun yaşamazsınız. Yerleşik eklentilerin tamamının kullanımı güvenlidir.

Yine de hesabınız sizin için çok önemliyse ve hesabın kapatılması sizin için büyük bir sorun olacaksa, sırf güvende olmak için hiçbir istemci modunu (forscord ile sınırlı değil) kullanmamalısınız.

Ayrıca, yasaklanabileceğiniz bir sunucuda forscord içeren ekran görüntüleri paylaşmamaya dikkat edin.

</details>
