# Tema Öznitelikleri

Bu eklenti, Discord içindeki çeşitli öğelere veri öznitelikleri ve CSS değişkenleri ekler

Bu sayede temalar bu öğeleri daha kolay biçimlendirebilir, hatta başka türlü mümkün olmayacak şeyler yapabilir

## Kullanılabilir Öznitelikler

### Tüm Sekme Çubukları (Kullanıcı Ayarları, Sunucu Ayarları vb.)

`data-tab-id`, o sekmenin kimliğini içerir

![image](../../../docs/plugin-media/themeAttributes-1.png)

### Sohbet Mesajları

- `data-author-id`, yazarın kimliğini içerir
- `data-author-username`, yazarın kullanıcı adını içerir
- `data-is-self`, bunun geçerli kullanıcının mesajı olup olmadığını belirten bir boolean değerdir

![image](../../../docs/plugin-media/themeAttributes-2.png)

## CSS Değişkenleri

### Avatarlar

`--avatar-url-<çözünürlük>`, kullanıcı avatarının, `128, 256, 512, 1024, 2048, 4096` çözünürlüklerine göre boyut parametresi ayarlanmış bir URL'sini içerir.

![image](../../../docs/plugin-media/themeAttributes-3.png)
