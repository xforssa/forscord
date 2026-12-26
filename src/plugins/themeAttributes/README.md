# Tema Öznitelikleri

Bu eklenti, Discord içindeki çeşitli öğelere veri öznitelikleri ve CSS değişkenleri ekler

Bu sayede temalar bu öğeleri daha kolay biçimlendirebilir, hatta başka türlü mümkün olmayacak şeyler yapabilir

## Kullanılabilir Öznitelikler

### Tüm Sekme Çubukları (Kullanıcı Ayarları, Sunucu Ayarları vb.)

`data-tab-id`, o sekmenin kimliğini içerir

![image](https://github.com/Vendicated/Vencord/assets/45497981/1263b782-f673-4f09-820c-4cc366d062ad)

### Sohbet Mesajları

- `data-author-id`, yazarın kimliğini içerir
- `data-author-username`, yazarın kullanıcı adını içerir
- `data-is-self`, bunun geçerli kullanıcının mesajı olup olmadığını belirten bir boolean değerdir

![image](https://github.com/Vendicated/Vencord/assets/45497981/34bd5053-3381-402f-82b2-9c812cc7e122)

## CSS Değişkenleri

### Avatarlar

`--avatar-url-<çözünürlük>`, kullanıcı avatarının, `128, 256, 512, 1024, 2048, 4096` çözünürlüklerine göre boyut parametresi ayarlanmış bir URL'sini içerir.

![image](https://github.com/Vendicated/Vencord/assets/26598490/192ddac0-c827-472f-9933-fa99ff36f723)
