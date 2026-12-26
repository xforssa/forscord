# forscord'a katkıda bulunma

forscord, [Vencord](https://github.com/Vendicated/Vencord) projesinin bir çatalıdır. Kodun büyük bölümü orijinal projeden gelir; bu nedenle geliştirme belgeleri, mimari ve eklenti API'leri için orijinal projenin belgeleri de geçerlidir: <https://docs.vencord.dev>.

## Yapay zekâ politikası

<!-- Bu bölüm büyük oranda Ghostty'den alınıp Vencord için uyarlanmıştır (Mitchell Hashimoto'ya teşekkürler); forscord'da da aynen geçerlidir -->

Yapay zekâ kullanımı için katı kurallar vardır:

- **Özensiz yapay zekâ çıktısı engellenmeyle sonuçlanır.** Gönderdiğiniz kod veya metin, insan incelemesi ve temizliği olmadan açıkça yapay zekâ ile üretilmişse katkıda bulunmanız engellenir. Özensiz çıktı örnekleri: gereksiz uzun metinler, gereksiz yorum satırları, fazla karmaşık kod, proje kurallarına uyulmaması ve insan emeğinin az olduğunu gösteren diğer işaretler.

- **Yapay zekânın her türlü kullanımı açıkça belirtilmelidir.** Kullandığınız aracı (ör. Claude Code, Codex) ve işin ne ölçüde yapay zekâ destekli olduğunu belirtmelisiniz. Commit mesajları bir `Assisted-by: Model` künyesi içermelidir.

- **Döngüdeki insan, tüm kodu tam olarak anlamalıdır.** Yaptığınız değişikliklerin ne yaptığını ve sistemin geri kalanıyla nasıl etkileştiğini yapay zekâ araçlarının yardımı olmadan açıklayamıyorsanız bu projeye katkıda bulunmayın.

- **Sorun kayıtlarına, tartışmalara veya çekme isteklerine yapay zekânın ürettiği metinleri yapıştırmayın.** Yapay zekâ gereksiz yere ayrıntılı olmaya ve ana noktadan uzaklaştıran gürültü eklemeye çok yatkındır. Yardım almak için kullanabilirsiniz ancak metni kısaltmanız ve özlü, konuyla ilgili tutmanız gerekir.

## Nasıl katkıda bulunulur

Katkılar çekme istekleri (pull request) ile gönderilir. Git'e yeniyseniz [bu rehbere](https://opensource.com/article/19/7/create-pull-request-github) göz atın.

Çekme istekleri `main` veya `dev` dalına yapılabilir. Ancak ileri düzey bir kullanıcı değilseniz `main` dalına bağlı kalmanızı öneririm.
Çünkü `dev` dalı kararsız değişiklikler içerebilir ve sık sık zorla (force) gönderilebilir; bu da çekme isteğinizde çakışmalara yol açabilir.

Büyük bir değişiklik üzerinde çalışmadan önce, "Bunu kendim yapmaya istekliyim" kutusunu işaretleyerek bir özellik isteği açmanızı şiddetle öneririm.
Böylece siz zaman ayırmadan önce konuyu tartışabiliriz. Bu, özelliğin fazla nişe yönelik bulunması veya başka bir nedenle reddedilmesi durumunda size çok zaman kazandırır.

## Eklenti yazmak

Katkıda bulunmanın başlıca yolu eklenti yazmaktır.

Eklentinize başlamadan önce:
- Eklentinin kullanıcı kitlesinin büyük bir bölümüne yararlı olup olmayacağını düşünün. Nişe yönelik eklentiler kabul edilmez
- Benzer bir eklenti üzerinde çalışan biri olup olmadığını görmek için mevcut çekme isteklerine bakın
- Eklentinizin yasaklanmaması için aşağıdaki eklenti kurallarını inceleyin

### Eklenti kuralları

- `/cat` gibi basit eğik çizgi komutu eklentileri yok. Bunun yerine [kullanıcı tarafından kurulabilen bir Discord botu](https://discord.com/developers/docs/change-log#userinstallable-apps-preview) yapın
- "Let me Google that for you" gibi basit metin değiştirme eklentileri yok. Bunu TextReplace eklentisi yapabilir
- Ham DOM manipülasyonu yok. Düzgün yama (patch) ve React kullanın
- FakeDeafen veya FakeMute yok
- StereoMic yok
- Arayüz öğelerini yalnızca gizleyen veya yeniden tasarlayan eklentiler yok. Bu CSS ile yapılabilir
- Belirli Discord botlarıyla etkileşen eklentiler yok (YouTube WatchTogether gibi resmî Discord uygulamaları sorun değil)
- Selfbot veya API istek yağdırma yok (animasyonlu durum, mesaj temizleyici, otomatik yanıt, Nitro avcıları vb.)
- Güvenilmeyen üçüncü taraf API'leri yok. Google veya GitHub gibi yaygın hizmetler sorun değil ancak kendi barındırılan sunucular kesinlikle yok
- Kullanıcının kendi API anahtarını girmesini gerektiren eklentiler yok
- Kesinlikle gerekli ve haklı değilse yeni bağımlılık eklemeyin

## forscord'un kendisini geliştirmek

forscord'u geliştirmek için fikirleriniz varsa veya yeni bir eklenti API'si önermek istiyorsanız, tartışabilmemiz için bir özellik isteği açabilirsiniz.

Bir hata veya yazım yanlışı fark ederseniz düzeltmekten çekinmeyin!

Türkçe çevirilerde bir hata, tutarsızlık veya daha doğal bir ifade fark ederseniz, ilgili dosyada düzeltip bir çekme isteği olarak gönderebilirsiniz. Çevirilerde şu kurallara uyun:
- Marka adı her yerde küçük harfle `forscord` yazılır (cümle başında bile)
- `{değişken}`, `${…}` ve benzeri yer tutucuları, biçimlendirmeyi ve eklenti `name` alanlarını değiştirmeyin
- Yama (`patches`) içindeki `find` / `match` / `replace` değerlerine ve Discord'un kendi metin anahtarlarına dokunmayın

## Belgelere katkıda bulunmak

Orijinal projenin belgelerinin kaynak kodu <https://github.com/Vencord/Docs> adresindedir.

Güncelliğini yitirmiş, hatalı veya eksik bir şey görürseniz lütfen düzeltin!
Yeni bir sayfa eklenmesi gerektiğini düşünüyorsanız bir sorun kaydı aracılığıyla önerin, tartışalım.

## Discord topluluğunda kullanıcılara yardım etmek

Orijinal projenin [Discord topluluğunda](https://vencord.dev/discord) açık bir destek kanalı vardır.
Orada kullanıcılara yardım etmek her zaman takdir edilir. Ne kadar çok kişi olursa o kadar iyi.
