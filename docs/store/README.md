# Publishing Caret in the Microsoft Store

Everything needed for the submission is in this folder:

| File | What it is |
| --- | --- |
| [listing.en.md](listing.en.md), [listing.fr.md](listing.fr.md), [listing.es.md](listing.es.md), [listing.pl.md](listing.pl.md), [listing.pt.md](listing.pt.md) | Store listing texts, field by field |
| [screenshots/](screenshots) | Nine 1920×1080 screenshots for each language (`en`, `fr`, `es`, `pl`, `pt`), made with fictional documents and emails |
| [../../PRIVACY.md](../../PRIVACY.md) | Privacy policy (English, French, Spanish, Polish, Portuguese) |

Caret is in the Store (Store ID `9N617SHLQM8G`, page: <https://apps.microsoft.com/detail/9n617shlqm8g>), so companies can deploy it with Intune: see [../deployment.md](../deployment.md).

## Before you start

- **Turn on GitHub Issues** for the repository (Settings → Features → Issues). The privacy policy and the Store listing give it as the support contact.
- **Privacy policy URL:** `https://github.com/fegyenc/Caret/blob/main/PRIVACY.md` (valid once this branch is merged).

## 1. Create a Partner Center account

Go to <https://partner.microsoft.com/dashboard/registration> and sign up with a Microsoft account.

- **Individual** account: registration is free for individual developers (check the current terms when you sign up). The publisher name shown in the Store is your own name or the name you choose.
- **Company** account: a one-time fee and verification of the company. Only choose this if the company itself will publish Caret.

Identity verification can take from a few hours to a few days.

## 2. Reserve the name

Partner Center → Apps and games → **New product** → MSIX or PWA app → reserve **Caret**. If it's taken, try **Caret Markdown** (the listing files mention alternatives).

## 3. Package identity

The app is reserved as **Caret – Markdown & Document Converter** (Store ID `9N617SHLQM8G`). Its Partner Center identity is built into the project and used only for Store builds (`Typedown.WinUI.csproj`, `StoreBuild`):

```xml
<Identity Name="FerencWorks.CaretMarkdownDocumentConverter" Publisher="CN=5B5605EC-AA08-41C3-8C90-78B9E7C00DEF" />
<PublisherDisplayName>Ferenc Works</PublisherDisplayName>
```

`Package.appxmanifest` itself keeps the GitHub identity (`Caret`, `CN=Caret`), because the GitHub releases are signed with the project's own certificate and the publisher has to match it. To Windows the two are different apps, so a GitHub install and a Store install can sit side by side; someone switching to the Store version can uninstall the GitHub one.

## 4. Build the Store package

`-p:StoreBuild=true` writes a copy of the manifest with the Store identity and the reserved name (`obj\StoreManifest`) and leaves the package unsigned, because the Store signs it. Build x64 and ARM64 (Snapdragon laptops), then bundle them:

```ps
cd Dev\Typedown.WinUI
msbuild Typedown.WinUI.csproj -restore -p:Configuration=Release -p:Platform=x64 -p:StoreBuild=true -p:GenerateAppxPackageOnBuild=true -p:AppxPackageDir=bin\Store\x64\
msbuild Typedown.WinUI.csproj -restore -p:Configuration=Release -p:Platform=ARM64 -p:StoreBuild=true -p:GenerateAppxPackageOnBuild=true -p:AppxPackageDir=bin\Store\ARM64\
mkdir bin\Store\bundle
copy bin\Store\x64\*\*.msix bin\Store\bundle\
copy bin\Store\ARM64\*\*.msix bin\Store\bundle\
makeappx bundle /d bin\Store\bundle /p bin\Store\Caret_Store.msixbundle /bv <version>
```

`makeappx.exe` is in the Windows SDK (`C:\Program Files (x86)\Windows Kits\10\bin\<version>\x64\`). Both packages must have the same version. Bump `Package.appxmanifest`'s version for every submission. The Store only accepts a higher version than the last one it published.

**Optional but recommended:** run the Windows App Certification Kit on the package before uploading (`appcert.exe`, also in the Windows SDK). It runs the same basic tests as Store certification.

## 5. Fill in the submission

| Section | What to enter |
| --- | --- |
| **Pricing and availability** | Free. All markets (or pick yours). Visibility: public. |
| **Properties** | Category **Productivity**. Privacy policy URL (above). Website: `https://github.com/fegyenc/Caret`. Support contact: `https://github.com/fegyenc/Caret/issues`. |
| **Age ratings** | Answer the questionnaire; see below. Expected result: suitable for everyone (3+ / Everyone). |
| **Packages** | Upload the `.msixupload` or `.msixbundle`. Device family: Desktop. |
| **Store listings** | Add **English**, **French** and **Spanish**; paste from the listing files (plain text, so nothing needs stripping; the Store shows any `*` or `#` as typed) and upload the nine screenshots from `screenshots/<language>/` in order (1 to 9) with their captions. **Polish** (offered once the package includes `Strings\pl`, from the version after 1.6.0.0): paste `listing.pl.md` the same way and upload the nine from `screenshots/pl/`. **Portuguese (Brazil)** (same condition, `Strings\pt`): paste `listing.pt.md` the same way; upload the nine from `screenshots/pt/` (made from the real app in Portuguese with fictional Brazilian documents). |
| **Submission options → restricted capabilities** | Justification for `runFullTrust`, below. |
| **Notes for certification** | Below. |

### Age rating questionnaire

Caret is a productivity app: choose the category **Productivity / utility (not a game)**, then answer:

- Violence, fear, sexuality, profanity, drugs, gambling: **No**
- Does the app let users interact or exchange content with other users? **No**
- Does the app share the user's location? **No**
- Does the app allow digital purchases? **No**
- Does the app collect personal information? **No**
- Unrestricted internet access (web browsing)? **No.** Links in notes open in the user's own browser.

### runFullTrust justification

> Caret is a desktop app built with WinUI 3 and the Windows App SDK, packaged as MSIX. runFullTrust is the standard capability for packaged desktop apps. Caret needs it to open, edit and save the user's Markdown and Office files anywhere on their disk (including a folder workspace), to host the editor in WebView2, and to use the Windows clipboard and file dialogs. It installs no services or drivers and needs no administrator rights.

### Notes for certification

> No account or sign-in is needed.
> To test the main feature, click "Convert to Markdown" in the left sidebar (just below Home), then "Choose files..." and pick any .docx, .xlsx, .pptx or .pdf file. Conversion runs entirely offline; a .md file is written next to the original and listed with its size and an estimated token count. "Open" shows the result in the editor.
> In the Microsoft Store version the app never downloads code: the optional MarkItDown installer and the GitHub update check are turned off automatically.

## 6. After certification

Certification usually takes a few days. Caret went live with 1.2.1; 1.5.0.0 was the first update and 1.6.0.0 the second. Its Store page is <https://apps.microsoft.com/detail/9n617shlqm8g> and its Store ID `9N617SHLQM8G`; give both to your IT department for Intune: see [../deployment.md](../deployment.md).

For updates: bump the version, rebuild, and create a new submission with the new package. Listings and screenshots carry over; replace them when the listing files or screenshots here change.

**Version 1.5.0.0** (the first update after 1.2.1; 1.4.0.0 was never submitted): build the bundle as in step 4 with `/bv 1.5.0.0` and upload `bin\Store\Caret_Store.msixbundle`. In each language, paste the new description, "What's new", features and captions, and replace the three old screenshots with the six in `screenshots/<language>/`. The "What's new" text covers everything since 1.2.1 (Outlook emails from 1.3, tabs and the new interface from 1.4, dragging tabs, the collapsible sidebar and names found in greetings from 1.5).

**Version 1.6.0.0** (the second update): build the bundle as in step 4 with `/bv 1.6.0.0` and upload `bin\Store\Caret_Store.msixbundle`. In each language, paste the new "What's new", the description paragraph about converting files, and features 1, 7 and 9 (right-click in File Explorer, PDF structure, dropping a tab on another window). The six screenshots per language are unchanged: nothing they show was redesigned. "What's new" covers 1.6 only (right-click Convert to Markdown, merging tabs, the editor's right-click menu, and better conversion of PDF, Word, Excel, PowerPoint and email).

**Version 2.0.0.0** (the third update; 1.7.0.0 was built but never submitted): build the bundle as in step 4 with `/bv 2.0.0.0` and upload `bin\Store\Caret_Store.msixbundle`. The package now carries Polish and Brazilian Portuguese, so **add a Polish and a Portuguese listing** (every field, from `listing.pl.md` and `listing.pt.md`); in English, French and Spanish replace every field, because the listings were rewritten: the **short title** (limit 50), the **short description**, the **description** (it now leads with track changes and with speech marks and the teleprompter), "What's new" (limit 1,500), the **20 features**, the **captions** and the **search terms** (7: track changes, teleprompter, speech marks, markdown editor, criticmarkup and two conversion terms, each in the language of the listing; the limits are in the headings of the listing files). Upload the **nine screenshots** per language in order: 1 track changes, 2 the teleprompter, 3 speech marks, then the six that were there. Replace the old six, whose file names changed (4 to 9). The product name stays as it is: Caret is reserved under "Caret – Markdown & Document Converter"; a name with more keywords would mean reserving a new one, and Microsoft's rules ask for names that describe the app without keyword stuffing, so the short title and the search terms carry the new words instead.

**Version 2.0.1.0** (the fourth update; submit it only after 2.0.0.0 is live, because a second submission cannot be started while one is in certification): build the bundle as in step 4 with `/bv 2.0.1.0` and upload `bin\Store\Caret_Store.msixbundle`. Nothing else in the listings changes: in each of the five languages, and also in the plain English, French and Spanish listings that Partner Center shows next to the regional ones, replace only **What's new in this version** with the block of the listing file (it says what was fixed in Write changes into the document and recalls 2.0), and keep the screenshots, captions and search terms.

**Version 2.5.0.0** (the fifth update; submit it only after 2.0.1.0 is live, because a second submission cannot be started while one is in certification): build the bundle as in step 4 with `/bv 2.5.0.0` and upload `bin\Store\Caret_Store.msixbundle`. In each of the five languages, and also in the plain English, French and Spanish listings that Partner Center shows next to the regional ones, replace from the listing file: the **short description**, the **description** (a new section, *Export to Word*), **What's new in this version**, **feature 18**, the **captions** (a tenth one) and the **search terms** (*criticmarkup* is replaced by *markdown to word* in the language of the listing). Upload the tenth screenshot, `10-word.png`, after the nine that are there. The product name and the short title stay as they are. Nothing in the listings says the export is first or unique: it is a feature, and the claims are the ones the app can show.

**Version 2.6.0.0** (the sixth update; submit it only after 2.5.0.0 is live): build the bundle as in step 4 with `/bv 2.6.0.0` and upload `bin\Store\Caret_Store.msixbundle`. In each of the five languages, and also in the plain English, French and Spanish listings that Partner Center shows next to the regional ones, replace from the listing file: the **description** (a new section, *Find your way around*), **What's new in this version**, **feature 17** and **feature 19**. There are no new screenshots: the ten of 2.5.0.0 stay with their captions, the short description and the search terms stay too. Note for the certification: the app now keeps local copies of saved notes (the History tab; 50 per note, 30 days, the newest copy of a note always stays, on the device only, with a switch to turn it off), and the privacy policy says so.

**Version 2.7.0.0** (the seventh update; submit it only after 2.6.0.0 is live): build the bundle as in step 4 with `/bv 2.7.0.0` and upload `bin\Store\Caret_Store.msixbundle`. In each of the five languages, and also in the plain English, French and Spanish listings that Partner Center shows next to the regional ones, replace from the listing file: the **short description** (one sentence about XML), the **description** (a new section, *Read and edit XML files*; to stay under the 10,000 characters the three paragraphs *Spelling like in Word*, *Work on several documents* and *Make it yours* are gone, their points are in features 13, 15 and 16 and in one bullet of the last list), **What's new in this version**, **features 2 to 9** (the old features 2 and 3 are now one, number 2, so 3 to 6 are the old 4 to 7; the old starter-templates feature 8 is gone; two XML features, 8 and 9, follow the conversion one, 7), the **captions** (6 and 9 are new) and the **search terms** (*speech marks* and *docx to markdown* are replaced by *xml viewer* and *xml editor* in the language of the listing). Screenshots: upload `6-xml-edit.png` and `9-xml.png` of each language and take out `6-tabs.png` and `9-start.png`, because the Store shows at most ten; the other eight stay. Note for the certification: the package now registers Caret for `.xml`, `.xsd`, `.xsl` and `.xslt` files in *Open with* (a second `windows.fileTypeAssociation`; it does not take over the default app), and nothing is sent anywhere: the XML is read and checked on the PC.

**Version 2.9.0.0** (the eighth update; submit it only after 2.7.0.0 is live, and note that 2.8 was never released: the changes of two versions are in this one): build the bundle as in step 4 with `/bv 2.9.0.0` and upload `bin\Store\Caret_Store.msixbundle`. In each of the five languages, and also in the plain English, French and Spanish listings that Partner Center shows next to the regional ones, replace from the listing file: the **description** (a sentence more in the XML section, in the conversion section, in the Outlook section and in the Word export section), the **What's new** and **product features** 7, 8, 9, 10 and 18. The short description, the captions, the search terms and the ten screenshots are unchanged.

**Version 2.10.0.0** (the ninth update; 2.9.0.0 is live; there was no 2.9.1 release, its one change is in this one): build the bundle as in step 4 with `/bv 2.10.0.0` and upload `bin\Store\Caret_Store.msixbundle`. In each of the five languages, and also in the plain English, French and Spanish listings that Partner Center shows next to the regional ones, replace only the **What's new** from the listing file. The description, the product features, the short description, the captions, the search terms and the ten screenshots are unchanged. **Screenshots for 2.10:** `4-convert.png` is retaken (the new sidebar and the OCR options, with a scanned PDF and a picture read by OCR) and `7-ocr-screenshot.png` replaces `7-split-dark.png` (a screenshot and the text that *Paste text from picture* read from it); in Partner Center upload both for each of the five languages and change the captions 4 and 7 from the listing files. The invoice in the picture is in English in every language, because only the English OCR was installed when they were made. The other eight screenshots still show the sidebar of 2.9 (Create / Convert to Markdown).

**Version 2.11.0.0** (the tenth update; 2.10.0.0 is live): build the bundle as in step 4 with `/bv 2.11.0.0` and upload `bin\Store\Caret_Store.msixbundle`. In each of the five languages, and also in the plain English, French and Spanish listings that Partner Center shows next to the regional ones, replace only the **What's new** from the listing file. The description, the product features, the short description, the captions, the search terms and the ten screenshots are unchanged.

**Version 2.12.0.0** (the eleventh update; 2.11.0.0 is live): build the bundle as in step 4 with `/bv 2.12.0.0` and upload `bin\Store\Caret_Store.msixbundle`. In each of the five languages, and also in the plain English, French and Spanish listings that Partner Center shows next to the regional ones, replace only the **What's new** from the listing file. The description, the product features, the short description, the captions, the search terms and the ten screenshots are unchanged.

**Version 2.13.0.0** (the twelfth update; 2.12.0.0 is live): build the bundle as in step 4 with `/bv 2.13.0.0` and upload `bin\Store\Caret_Store.msixbundle`. In each of the five languages, and also in the plain English, French and Spanish listings that Partner Center shows next to the regional ones, replace only the **What's new** from the listing file. The description, the product features, the short description, the captions, the search terms and the ten screenshots are unchanged. Note for the certification: the app no longer loads pictures from the internet in a note until the user allows it (a new setting, Ask by default), and no longer starts its editor view with web security turned off.

**Version 2.14.0.0** (the thirteenth update; 2.13.0.0 was submitted on 2026-12-03): build the bundle as in step 4 with `/bv 2.14.0.0` and upload `bin\Store\Caret_Store.msixbundle`. In each of the five languages, and also in the plain English, French and Spanish listings that Partner Center shows next to the regional ones, replace only the **What's new** from the listing file. The description, the product features, the short description, the captions, the search terms and the ten screenshots are unchanged.
