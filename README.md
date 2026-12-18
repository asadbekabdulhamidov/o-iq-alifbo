# Ochiq Alifbo

O'zbek alifbosi o'giruvchisi — **ochiq kodli, obunasiz, to'lovsiz** (MIT). Yangi lotin alifbosi (ö, ğ, ş, ç), eski lotin (oʻ, gʻ, sh, ch) va kirill o'rtasida o'giradi.

## Imkoniyatlar
- **Yozganda almashtirish** (Windows): istalgan dasturda yozing, so'z tugashi bilan (probel, tinish belgisi, Enter) yangi alifboga o'tadi. Almashgandan keyin darhol Backspace — asl holiga qaytadi; bir so'zni ikki marta qaytarsangiz, dastur uni **doimiy eslab qoladi** (keyin hech qachon o'girilmaydi). Bir martalik Backspace oddiy xato tuzatish deb hisoblanadi.
- **O'zingiz o'rgatasiz**: "Hech qachon o'girilmaydigan so'zlar" ro'yxati (Sozlamalar), "Imkoniyatlar" sahifasida esa bitta so'zni tez qo'shish maydoni.
- **Inglizcha so'z va gaplarga tegmaydi**: shop, shopping, check, chat…; inglizcha gap (you, the, for… ko'p bo'lsa) butunlay o'zgarishsiz qoladi.
- **Belgilangan matnni o'girish**: `Ctrl+Shift+Y` (band bo'lsa avtomatik `Ctrl+Alt+Y` yoki `Alt+Shift+Y`; amaldagisi "Imkoniyatlar" sahifasida ko'rinadi). Belgilanmagan bo'lsa, kursordan oldingi so'z. Word/HTML formatlari saqlanadi.
- **Belgilash tugmalari**: istalgan dasturda matnni sichqoncha bilan belgilang (yoki so'zni ikki marta bosing) — yonida kichik panel chiqadi: **Yangi alifbo · Lotin · Kirill**. Bosilgan alifboga o'girilib, belgilangan matn o'rniga yoziladi. Panel fokusni olmaydi, boshqa joy bosilsa yoki tugma bosilsa yopiladi. Sozlamalarda o'chirsa bo'ladi.
- **Xato haqida xabar berish**: tugma faqat versiya va o'girilmasin ro'yxatini buferga nusxalaydi — o'zingiz dasturchiga yuborasiz. Hech narsa avtomatik yuborilmaydi.
- **Uch yo'nalish**: yangi lotin / eski lotin / kirill (kirill → lotinda ruscha matn avtomatik aniqlanib, tegilmaydi).
- **Aqlli qoidalar**: havola, e-pochta, @username, #teg, \`kod\`, iPhone/camelCase, raqamli so'zlar o'zgarmaydi; `tog'` va `'qo'shtirnoq'` farqlanadi; AQSh→AQŞ, Is'hoq, mo'tabar, rus o'zlashmalari (sirk→цирк, станция↔stansiya) va h.k.
- Parol maydonlarida va istisno dasturlarda (Bloknot, VS Code, terminal…) ishlamaydi — sozlanadi.
- Yozganingiz **hech qayerga yuborilmaydi va saqlanmaydi**; internet kerak emas.

## Yig'ish (Windows)
.NET 8 SDK o'rnating, so'ng `build.bat` — natija: `publish\OchiqAlifbo.exe` (bitta fayl). Yoki GitHub'ga yuklasangiz, Actions o'zi yig'ib beradi.

## Buyruq satri (har qanday tizimda)
```
echo O'zbekiston | dotnet run --project src/OchiqAlifbo.Cli -- --to yangi     # Özbekiston
dotnet run --project src/OchiqAlifbo.Cli -- --to kirill fayl.txt
```

## Tuzilishi
- `src/OchiqAlifbo.Core` — o'girish yadrosi (platformaga bog'liq emas), `tests/` — 89 ta test
- `src/OchiqAlifbo.App` — Windows trey dasturi (WinForms)
- `src/OchiqAlifbo.Cli` — buyruq satri

## Eslatma
Imlo qoidalari ommaviy manbalar va sinovlar asosida yozilgan; istisno so'zlar `Lexicon.cs` ga qo'shiladi. Xatolikni topsangiz, test bilan birga tuzating.
