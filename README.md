# OpenLock

**Canlı ekran koruması** — Render ve arka plan işleri çalışmaya devam eder; klavye ve fare PIN ile kilitlenir. Windows, yerel, internetsiz.

## İndir / Download

| | |
|---|---|
| **Doğrudan EXE** | [**OpenLock.exe indir**](https://github.com/kenyoste/openlock/releases/latest/download/OpenLock.exe) |
| **Son sürüm (release)** | [Releases](https://github.com/kenyoste/openlock/releases/latest) |

### Kurulum

1. `OpenLock.exe` dosyasını indir (yanında `OpenLock.exe.config` varsa aynı klasöre koy).
2. Yazılabilir bir klasöre koy (ör. `C:\Program Files\OpenLock` veya Masaüstü).
3. Çift tıkla. İlk PIN varsayılan olarak ayarlıdır; **PIN ayarları**ndan değiştir.
4. **Ctrl + Alt + L** veya **Ekranı kilitle** ile koruma açılır.
5. Sağ üstten **15 dil** arasından seçim yapılabilir (Türkçe / English dahil).

> PIN yalnızca yerelde, şifreli (`data/pin.dat`, Windows DPAPI + PBKDF2) saklanır. Windows parolanız okunmaz.

## Özellikler

- Ekran görüntüsü alınmaz; açık pencereler (ör. video render) çalışır.
- Şeffaf koruma katmanı; fare/klavye hareketinde PIN istenir.
- 15 saniyelik deneme modu.
- Bildirim alanından yönetim; otomatik uyku engelleme seçeneği.

## Depo içeriği (public)

Bu repo **sadece derlenmiş uygulamayı** yayınlar. `.cs` / kaynak dosyası **burada yok** — okunamaz çünkü hiç yüklenmez.

| Dosya | Açıklama |
|--------|-----------|
| `download/OpenLock.exe` | Windows uygulaması (64-bit) |
| `download/OpenLock.exe.config` | .NET Framework 4.x yapılandırması |

## Kaynak kod (kapalı)

Kaynak kod **[private `openlock-source`](https://github.com/kenyoste/openlock-source)** deposunda (yalnızca repo sahibi / davetliler görür).  
Public’te kodu “şifreli ama repoda” tutmak GitHub’da mümkün değil: dosya public’teyse okunur. Kapalı kaynak = **private repo + public’te yalnızca EXE**.

## Gereksinimler

- Windows 10/11 (64-bit)
- [.NET Framework 4.8](https://dotnet.microsoft.com/download/dotnet-framework/net48) (çoğu sistemde yüklü)

## Güvenlik notu

Şeffaf kilit, tam Windows oturum kilidi değildir. Hassas ortamlarda **Windows kilidi (Win + L)** kullanın.

---

# English

Live screen guard: keeps the display and background tasks running; blocks keyboard/mouse until PIN. Offline, no ads.

**[Download OpenLock.exe](https://github.com/kenyoste/openlock/releases/latest/download/OpenLock.exe)** · [Latest release](https://github.com/kenyoste/openlock/releases/latest)

Source code is not published in this repository; only the built application and documentation are shared.