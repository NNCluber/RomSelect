# RomSelect

[English](../README.md) · [Français](README.fr.md) · [Deutsch](README.de.md) · [Italiano](README.it.md) · [Español](README.es.md) · [Português](README.pt.md) · [العربية](README.ar.md) · [Русский](README.ru.md) · [简体中文](README.zh-Hans.md) · [繁體中文](README.zh-Hant.md) · [日本語](README.ja.md) · [한국어](README.ko.md) · [Polski](README.pl.md)

مدير مجاني لمجموعات ROM الخاصة بـ MAME لنظام Windows 10/11 x64. يتعرف على الأرشيفات، ويتيح التصفية حسب النوع والنظام، والفحص باستخدام MAME، وتصدير الألعاب والتبعيات دون تعديل المصدر.

[![Ko-fi](https://img.shields.io/badge/Ko--fi-Support-72a4f2?logo=kofi)](https://ko-fi.com/M6F12DAJCX)

## RomSelect 1.10

- مساعدة قابلة للبحث بلا اتصال بـ13 لغة تشرح الأوامر والأعمدة والمرشحات والفحص والتصدير.
- التحقق تلقائيًا من تحديثات GitHub عند بدء التشغيل مفعل افتراضيًا وقابل للتغيير؛ لا تنزيل أو تثبيت دون تأكيد.
- إخفاء خيارات رمز GitHub للمستودع العام باستثناء حذف الرمز المحفوظ.
- عرض واضح لملاحظات Markdown مع تثبيت معلومات الإصدار والحجم، وترجمات مع الإنجليزية كخيار احتياطي.
- دعم اختياري عبر Ko-fi؛ GitHub بالإنجليزية ووثائق متعددة اللغات.

## تثبيت / التحديثات

[Releases](https://github.com/NNCluber/RomSelect/releases)

نزّل المثبت من Releases وشغّله. اختر اللغة والمجلدات أو تجاوز التهيئة. MAME اختياري للفهرسة ومطلوب للفحص.

الإعدادات ← التحديثات ← التحقق من التحديثات. المستودع العام لا يحتاج حسابًا، والخاص يحتاج رمز قراءة فقط. يمكن أيضًا اختيار ZIP دون فك ضغطه.

تُحفظ الإعدادات والفهرس ونتائج الفحص والملف التنفيذي السابق. لا ألعاب أو BIOS أو MAME مرفقة. الملفات غير موقعة؛ SHA-256 يتحقق من السلامة لا هوية الناشر.

## المساعدة

الإعدادات → المساعدة

- **مسح**
- **إعداد التصدير...**
- **خطوط التدقيق المسبق (المصدر)...**

## .NET 8 · C# · WPF · SQLite

```powershell
dotnet publish .\src\RomSelect.csproj -c Release -r win-x64 --self-contained true
```

طوّره NCluber بمساعدة ChatGPT (OpenAI). الاستخدام مجاني؛ يُحظر إعادة البيع والتوزيع المدفوع. راجع LICENSE.txt وTHIRD-PARTY.md.

[LICENSE](../LICENSE.txt) · [Third-party information](../THIRD-PARTY.md)
