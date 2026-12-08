# VETERİNER KLİNİĞİ RANDEVU VE HASTA TAKİP SİSTEMİ

**WEB PROGRAMLAMA PROJE RAPORU**

**Ad Soyad:** BASSAM RADMAN\
**Öğrenci No:** B211210583\
**Şube:** 1.B\
**GitHub:** https://github.com/bassam-radman/VeterinerKlinigi

---

## 1. Projenin Amacı

Bu projede bir veteriner kliniğinin günlük işlemlerini yönetebileceği web tabanlı bir uygulama geliştirdim.

Projenin amacı, veterinerlerin çalışma saatlerinin, randevuların, evcil hayvan bilgilerinin, muayene kayıtlarının ve aşı takibinin tek bir sistem üzerinden yönetilmesidir.

Uygulamayı geliştirirken farklı kullanıcıların yalnızca kendi yetkilerine uygun işlemleri yapabilmesine ve randevu oluşturma sırasında çakışmaların engellenmesine dikkat ettim.

## 2. Kullanılan Teknolojiler

Projeyi ASP.NET Core MVC ve C# kullanarak geliştirdim.

Kullandığım başlıca teknolojiler:

- ASP.NET Core MVC (.NET 10)
- Entity Framework Core
- SQLite
- ASP.NET Core Identity
- Bootstrap 5
- HTML, CSS ve JavaScript
- REST API
- Model Context Protocol (MCP)
- Git ve GitHub

Veritabanı işlemlerinde Entity Framework Core kullandım. Kullanıcı girişi ve rol yönetimini ASP.NET Core Identity ile gerçekleştirdim.

## 3. Kullanıcı Rolleri

Sistemde üç temel kullanıcı rolü bulunmaktadır.

**Admin:** Veteriner, hizmet, çalışma saati, randevu, evcil hayvan, muayene ve aşı kayıtlarını yönetebilir. Kullanıcı yönetimi ve raporlama ekranlarına erişebilir.

**Veteriner:** Kendi randevularını görüntüleyebilir, randevuları onaylayabilir veya reddedebilir. İlgili muayene kayıtlarını oluşturabilir ve düzenleyebilir.

**Üye:** Kendisine ait evcil hayvan kayıtlarını yönetebilir, randevu oluşturabilir ve ilgili sağlık bilgilerini görüntüleyebilir.

Yetkilendirme kontrolleri sunucu tarafında yapılmaktadır.

## 4. Veritabanı Tasarımı

Projede SQLite veritabanı kullandım. Veritabanını Entity Framework Core ile oluşturdum ve yönettim.

Uygulamaya ait sekiz temel model bulunmaktadır:

1. **Veteriner:** Veterinerin adı, uzmanlık alanı, açıklaması ve aktiflik durumunu tutar.
2. **VeterinerMusaitlik:** Veterinerin hangi günlerde, hangi saatler arasında çalıştığını saklar.
3. **Hizmet:** Klinik hizmetlerinin adı, süresi ve ücretini içerir.
4. **VeterinerHizmet:** Veterinerlerin verebildiği hizmetleri ilişkilendirir.
5. **EvcilHayvan:** Hayvanın adı, türü, ırkı, doğum tarihi, kilosu ve sahibini saklar.
6. **Randevu:** Randevu tarihi, süresi, ücreti, durumu, veterineri, hizmeti ve hayvanı içerir.
7. **MuayeneKaydi:** Muayene bulguları, teşhis, tedavi ve hekim notlarını saklar.
8. **AsiKaydi:** Uygulanan aşıları ve sonraki doz tarihlerini saklar.

Bunların dışında ASP.NET Core Identity tarafından kullanılan kullanıcı ve rol tabloları da bulunmaktadır.

### 4.1. Tablolar Arasındaki İlişkiler

Bir kullanıcı birden fazla evcil hayvana sahip olabilir.

Bir veterinerin birden fazla çalışma saati bulunabilir. Veterinerler birden fazla hizmet verebilir ve aynı hizmet farklı veterinerlere atanabilir. Bu ilişki için VeterinerHizmet tablosunu kullandım.

Her randevu bir evcil hayvan, bir veteriner ve bir hizmet ile ilişkilidir.

Bir randevu için en fazla bir muayene kaydı oluşturulabilir. Aynı veteriner-hizmet eşleşmesinin tekrar kaydedilmesi de veritabanındaki benzersiz indeks ile engellenmektedir.

İlişkili kayıtların yanlışlıkla silinmesini önlemek amacıyla bazı yabancı anahtar ilişkilerinde Restrict silme davranışı kullandım.

## 5. MVC Yapısı ve Uygulama Özellikleri

Projeyi Model-View-Controller mimarisine uygun olarak geliştirdim.

**Model** katmanında veritabanı nesnelerini ve doğrulama kurallarını tanımladım.

**View** katmanında kullanıcıların işlem yapabilecekleri Razor arayüzlerini hazırladım.

**Controller** katmanında kullanıcı isteklerini, yetkilendirme kontrollerini ve veritabanı işlemlerini yönettim.

Uygulamada veteriner, hizmet, evcil hayvan ve aşı kayıtları için ekleme, listeleme, güncelleme ve silme işlemleri bulunmaktadır.

Muayene kayıtlarında ise sağlık geçmişinin korunmasına önem verdim.

## 6. Randevu Yönetimi

Randevu sistemi projenin önemli bölümlerinden biridir.

Kullanıcı randevu oluşturmak istediğinde sistem seçilen veterinerin ilgili hizmeti verip vermediğini ve çalışma saatlerinin uygun olup olmadığını kontrol eder.

Ayrıca aynı zaman aralığında veterinerin veya evcil hayvanın başka bir randevusu olup olmadığını kontrol eder.

Randevular Bekliyor, Onaylandı, Reddedildi, Tamamlandı ve İptal Edildi durumlarıyla takip edilmektedir.

Çalışma saatlerinin düzenlenmesi ve silinmesi sırasında gelecekteki geçerli randevuların korunması için ek kontrol geliştirdim.

Bu kontrolü uygulama üzerinde test ettim. Var olan bir randevuyu çalışma saatleri dışında bırakacak değişiklikler engellendi.

## 7. REST API Entegrasyonu

Projede REST API kullanarak randevu işlemleri için ayrı uç noktalar geliştirdim.

Örneğin randevu oluşturma sayfasında uygun saatleri almak için REST API çağrısı yapılmaktadır.

API tarafında uygun saat sorgulama, aşı takvimi bilgilerini getirme ve randevu oluşturma işlemleri bulunmaktadır.

MVC ve API tarafında ortak iş kurallarını kullanmak amacıyla RandevuService ve AsiTakvimiService servislerinden yararlandım.

Böylece aynı doğrulama işlemlerini farklı bölümlerde tekrar yazmamaya çalıştım.

## 8. MCP Entegrasyonu

Projenin MCP bölümünde üç araç geliştirdim.

**uygun_saatler:** Belirtilen hizmet ve tarihe göre uygun randevu saatlerini getirir.

**asi_takvimi:** Kullanıcının erişim yetkisi bulunan evcil hayvana ait aşı kayıtlarını ve sonraki doz bilgilerini getirir.

**randevu_olustur:** Giriş yapan kullanıcının evcil hayvanı için yeni randevu oluşturur. Bu araç veritabanına yazma işlemi gerçekleştirir.

MCP sunucusunu Streamable HTTP üzerinden uygulamaya bağladım. Araçlara erişimde kimlik doğrulaması kullandım.

### 8.1. MCP Inspector Testleri

MCP araçlarını Inspector ile test ettim.

- `uygun_saatler` aracında 14.12.2026 tarihi ve 1 numaralı hizmet için 16 uygun saat getirildi.
- `asi_takvimi` aracında geçersiz ID kontrolü yapıldı. Ardından 1 numaralı evcil hayvanın bir aşı kaydı başarıyla getirildi.
- `randevu_olustur` aracında önce hatalı tarih biçiminin reddedildiği doğrulandı.
- Sonrasında MCP üzerinden 9 numaralı test randevusu oluşturuldu.
- Oluşturulan randevu MVC yönetim ekranında görüntülendi ve test sonunda iptal edildi.

Bu testlerle MCP araçlarının hem okuma hem de yazma işlemleri doğrulandı.

## 9. Güvenlik ve Veri Doğrulama

Projede kullanıcı girişi için ASP.NET Core Identity kullandım.

Admin ve Veteriner rollerinin erişebileceği sayfaları ayırdım. Veterinerlerin kendilerine ait olmayan muayene ve randevu bilgilerini değiştirmemesi için kontroller uyguladım.

Form işlemlerinde Anti-Forgery doğrulaması kullandım.

Ayrıca geçersiz veri girişlerini, mükerrer hizmet atamalarını ve çakışan randevuları engelleyen kontroller hazırladım.

Gelecekteki randevulara bağlı çalışma saatlerinin değiştirilmesi veya silinmesi sırasında da koruma uyguladım.

## 10. Gerçekleştirilen Testler

Uygulamayı geliştirirken aşağıdaki işlemleri manuel olarak test ettim:

- Veteriner ekleme, düzenleme ve silme
- Hizmet ekleme, düzenleme ve silme
- Evcil hayvan ekleme, düzenleme ve silme
- Aşı kaydı ekleme, düzenleme ve silme
- Muayene kayıtlarının düzenlenmesi
- Randevu çakışma kontrolleri
- Çalışma saatleri çakışma kontrolü
- Gelecekteki randevuların korunması
- Mükerrer hizmet atamasının engellenmesi
- Randevuya bağlı hizmet atamasının korunması
- Veteriner rolünün yetki kontrolleri
- REST API üzerinden müsait saat sorgulama
- MCP Inspector üzerinden üç aracın test edilmesi
- MCP üzerinden randevu oluşturulması

Testlerde geçici kayıtlar oluşturdum ve işlemler tamamlandıktan sonra bu kayıtları temizledim veya iptal ettim.

## 11. Sonuç ve Değerlendirme

Bu projede ASP.NET Core MVC ile bir veteriner kliniğinin temel yönetim işlemlerini gerçekleştiren web uygulaması geliştirdim.

Proje boyunca veritabanı ilişkilerini kurmayı, Entity Framework Core kullanmayı, kullanıcı rollerini yönetmeyi ve farklı katmanlar arasında veri akışı oluşturmayı uygulamalı olarak çalıştım.

Özellikle randevu çakışmalarını engelleme, mevcut randevuları koruma, REST API entegrasyonu ve MCP araçlarını uygulamaya bağlama bölümleri üzerinde çalıştım.

Sonuç olarak temel klinik yönetim özelliklerini, rol tabanlı erişimi ve istenen entegrasyonları içeren bir uygulama ortaya çıktı. Uygulamanın temel işlevlerini manuel testlerle kontrol ettim.

## 12. GitHub ve Ekler

**Proje deposu:**\
https://github.com/bassam-radman/VeterinerKlinigi

**Ekler:**

- Uygulama ekran görüntüleri
- MCP Inspector test görüntüleri
- Proje kaynak kodları
- README dosyası
