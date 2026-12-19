<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/assets/showcase/title-dark.png">
    <img src="docs/assets/showcase/title-light.png" width="430" alt="Desktop Hover">
  </picture>
</p>

<p align="center">
  <a href="https://github.com/LaxZo/DesktopHover/releases/latest"><img height="18" src="https://img.shields.io/github/v/release/LaxZo/DesktopHover" alt="Jaunākais GitHub laidiens"></a>
  <a href="https://github.com/LaxZo/DesktopHover/releases"><img height="18" src="https://img.shields.io/github/downloads/LaxZo/DesktopHover/total?color=32cd32" alt="Visu GitHub laidienu failu lejupielāžu skaits"></a>
  <a href="#tēmas-un-valodas"><img height="18" src="https://img.shields.io/badge/languages-18-eaaa09" alt="18 saskarnes valodas"></a>
  <a href="https://github.com/LaxZo/DesktopHover/graphs/contributors"><img height="18" src="https://img.shields.io/github/contributors-anon/LaxZo/DesktopHover?color=daa520" alt="GitHub projekta līdzautori"></a>
</p>

<p align="center">
  <a href="README.md">English</a> · <strong>Latviešu</strong> · <a href="docs/i18n/README.ru.md">Русский</a> · <a href="docs/i18n/README.uk.md">Українська</a> · <a href="docs/i18n/README.lt.md">Lietuvių</a> · <a href="docs/i18n/README.et.md">Eesti</a> · <a href="docs/i18n/README.fi.md">Suomi</a> · <a href="docs/i18n/README.pl.md">Polski</a> · <a href="docs/i18n/README.de.md">Deutsch</a><br>
  <a href="docs/i18n/README.es.md">Español</a> · <a href="docs/i18n/README.fr.md">Français</a> · <a href="docs/i18n/README.pt.md">Português (Brasil)</a> · <a href="docs/i18n/README.it.md">Italiano</a> · <a href="docs/i18n/README.tr.md">Türkçe</a> · <a href="docs/i18n/README.id.md">Bahasa Indonesia</a> · <a href="docs/i18n/README.zh.md">简体中文</a> · <a href="docs/i18n/README.ja.md">日本語</a> · <a href="docs/i18n/README.ko.md">한국어</a>
</p>

<p align="center">
  <strong>Apskati failu, to neatverot.</strong><br>
  Uzved peles kursoru uz faila Windows darbvirsmā vai failu pārlūkā. Aizvirzot kursoru, priekšskatījums aizveras.
</p>

<p align="center">
  <a href="https://github.com/LaxZo/DesktopHover/releases/latest/download/DesktopHover.exe"><img src="docs/assets/showcase/download-lv.png" width="202" alt="Lejupielādēt Desktop Hover operētājsistēmai Windows x64 (.exe)"></a>
</p>

![Kursors atrodas uz faila Fjord.png darbvirsmā. Blakus redzama mājiņa pie ezera, faila nosaukums, attēla izmēri pikseļos un faila lielums.](docs/assets/showcase/hover.webp)

<p align="center">
  <a href="#darba-sākšana">Sākt</a> &nbsp;·&nbsp;
  <a href="#ekrānattēli">Ekrānattēli</a> &nbsp;·&nbsp;
  <a href="#atbalstītie-faili">Formāti</a> &nbsp;·&nbsp;
  <a href="#ja-kaut-kas-nedarbojas">Palīdzība</a>
</p>

## Darba sākšana

1. Lejupielādē un palaid [DesktopHover.exe](https://github.com/LaxZo/DesktopHover/releases/latest/download/DesktopHover.exe). Lietotnes ikona parādīsies Windows sistēmas teknē. Tā var būt paslēpto ikonu izvēlnē.
2. Uzved kursoru uz attēla, PDF dokumenta vai dziesmas. Lai priekšskatījums paliktu atvērts arī pēc kursora aizvirzīšanas, nospied <kbd>Ctrl+Alt+P</kbd>.
3. Noklikšķini uz teknes ikonas, lai atvērtu iestatījumus. Ar labo peles pogu atver ātro izvēlni. Ar <kbd>Ctrl+Alt+H</kbd> apturi vai atjauno priekšskatījumu rādīšanu.

Nepieciešama **64 bitu Windows** sistēma, .NET Framework 4.x ar Windows Forms un WPF, kā arī atbilstoši Windows kodeki audio un video failiem. Lietotne rāda tikai datorā pieejamos failus. Tā izlaiž tīkla diskus un failus, kas pieejami tikai tiešsaistē.

<details>
<summary>Palaišana bez instalēšanas, uzstādīšana un atjauninājumi</summary>

Ja vēlies lietotni izmantot bez instalēšanas, glabā `DesktopHover.exe`, [LICENSE](LICENSE) un [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) vienā mapē. Visi trīs faili ir [repozitorija ZIP arhīvā](https://github.com/LaxZo/DesktopHover/archive/refs/heads/main.zip). Priekšskatījumi darbojas Windows darbvirsmā un failu pārlūkā File Explorer.

**[Desktop Hover v2.2.3](docs/releases/v2.2.3.md)** PDF un EPUB meklēšanā rāda rezultātu skaitu un ļauj ar īsinājumtaustiņiem pāriet starp atbilstībām. EPUB nodaļas tagad seko grāmatas lasīšanas secībai. Uzlabota arī arhīvu filtrēšana un kārtošana. Sākot ar v2.1, iestatījumos vari izvēlēties **Atjaunināt**, kad poga ir pieejama. Vecākām versijām aizver lietotni teknes izvēlnē, aizstāj EXE un palaid lietotni vēlreiz.

Lejupielādes poga ved uz jaunāko publicēto laidienu. Vecākā [v1.6 laidiena](https://github.com/LaxZo/DesktopHover/releases/tag/v1.6) izpildfaila rekvizītos norādīta versija **1.5.2**.

### Uzstādīšana pašreizējam lietotājam

Lejupielādē vai klonē visu repozitoriju, tā mapē atver PowerShell un izpildi:

```powershell
powershell -ExecutionPolicy Bypass -File .\Install.ps1 -OpenSettings
```

Skripts iekopē lietotni un dokumentāciju mapē `%LOCALAPPDATA%\DesktopHover` un atver iestatījumus. **Pirmajā uzstādīšanas reizē tiek ieslēgta palaišana kopā ar Windows.** To var izslēgt iestatījumos. Atkārtota skripta palaišana atjaunina uzstādīto kopiju, saglabājot izvēlētos iestatījumus.

Atjauninot skripts pieprasa parastu aizvēršanos un sagaida iestatījumu saglabāšanu un priekšskatījumu/Explorer palīgprocesu pabeigšanu. Ja vecā palaistā versija šo pieprasījumu neatbalsta, vispirms aizver to teknes izvēlnē. Ja gaidīšanas laiks beidzas, uzstādītais izpildfails netiek aizstāts.

</details>

## Ekrānattēli

### Salīdzini divus attēlus

Piespraud attēlu ar **Ctrl+Alt+P**, atver **… → Salīdzināt ar…** un izvēlies otru attēlu. Velc sadalījuma līniju, lai atsegtu vienu vai otru attēlu. Ritinot mainās abu attēlu mērogs, bet, velkot attēlu, abi pārvietojas kopā. Ar dubultklikšķi atjauno sākuma skatu.

<p align="center"><img src="docs/assets/showcase/compare.gif" width="720" alt="Pārbīdāma līnija atsedz divus kalnu ainavas krāsu variantus"></p>

### Iekārto darbvietu

Uzved kursoru uz mapes, lai redzētu failu un apakšmapju skaitu un līdz četriem lokālo attēlu sīktēliem. Zīme **+** nozīmē, ka priekšskatījums sasniedzis 10 000 ierakstu robežu. Lai aprēķinātu izmēru kopā ar apakšmapēm, piespraud mapi un izvēlies **… → Aprēķināt mapes izmēru**. Aprēķinā izlaiž paslēptos, izslēgtos un tikai tiešsaistē pieejamos vienumus.

Lai paslēptu mapju priekšskatījumus, iestatījumos atver sadaļu **Ieslēgtie failu tipi** un izslēdz **Mapes**. Tas pats slēdzis pieejams arī sistēmas teknes izvēlnē. Izmaiņas saglabājas uzreiz. Mapēs esošo failu priekšskatījumi turpina darboties.

Atver **Pielāgot → Darbvieta → Mapju noteikumi**, izvēlies mapi un pielāgo priekšskatījuma platumu, aizkavi, skaļumu vai aktivizēšanas taustiņu. Spied **Atjaunināt** un pēc tam **Saglabāt**. Noteikums attiecas arī uz apakšmapēm, kurām nav sava noteikuma.

Sadaļā **Darbvieta** ieslēdz **Quick Look**, lai ar atstarpes taustiņu atvērtu atlasītā vienuma priekšskatījumu darbvirsmā vai File Explorer. Sesijas atjaunošana saglabā lokālos failu ceļus un logu novietojumu iestatījumu mapē. Pēc atjaunošanas multivides atskaņošana ir apturēta. Izslēdzot sesijas atjaunošanu, saglabātais saraksts tiek dzēsts.

<details>
<summary>Mapes priekšskatījuma un darbvietas ekrānattēli</summary>

| Uzvedot peli | Personalizācijas logā |
| --- | --- |
| ![Mapes saturs ar četriem sīktēliem](docs/assets/showcase/workspace-folder.png) | ![Formāta slēdzis un individuālie MP4 iestatījumi](docs/assets/preferences/formats-lv.png) |
| Piespraud mapi un izvēlnē **…** izvēlies **Aprēķināt mapes izmēru**. | Zem cilnes satura atver **Darbvieta**, lai pielāgotu mapju noteikumus, animācijas un profilus. |

![Mapju, Quick Look, sesijas atjaunošanas un lietotņu izņēmumu iestatījumi](docs/assets/showcase/workspace-general-lv.png)

![Mapes un tās apakšmapju priekšskatījuma iestatījumu rediģēšana](docs/assets/showcase/workspace-rules-lv.png)

</details>

<details>
<summary>Jaunie īsceļi un formāti</summary>

| Faila veids | Ko izmēģināt piespraustā logā |
| --- | --- |
| PDF | Ar **Ctrl+F** atver lapu sīktēlus, meklē un kopē Windows PDF filtra nolasīto tekstu. Skaitītājs rāda pašreizējās atbilstības numuru un kopējo skaitu. Skenētam dokumentam bez teksta slāņa meklēšana nav pieejama. |
| Excel, CSV un TSV | Izvēlies **Atlasīt šūnas**, maini kolonnu platumu, fiksē pirmo rindu un kopē apgabalu ar **Ctrl+C**. |
| Arhīvi | Izvēlies **Pārlūkot arhīvu** un nospied **Ctrl+F**, lai filtrētu pēc ceļa. Atlasi mapi vai noklikšķini uz kolonnas virsraksta, lai mainītu kārtošanas secību. Ar **Notīrīt filtrus** atkal redzēsi visu arhīvu. |
| Video un audio | Ar **J** vai **L** pārtin par piecām sekundēm. Ar **Shift** pārtin par desmit. **F11** ieslēdz pilnekrāna video. Uzved peli uz laika joslas, lai apskatītu kadru, ja to ļauj kodeks. Viļņu forma ir pieejama 8 un 16 bitu PCM WAV failiem. |
| Kods un žurnāli | Izmanto **Ctrl+G**, lai pārietu uz rindu. Izvēlnē **…** atver JSON un XML koku vai seko žurnāla beigām. |
| EPUB, CBZ un CBR | Atver **… → Pārlūkot saturu**, lai lasītu EPUB nodaļas grāmatā norādītajā secībā vai skatītu CBZ lapas numuru secībā. Ar **Ctrl+F** meklē atvērtajā EPUB nodaļā. Pārejot uz citu nodaļu, meklētais teksts paliek laukā. CBR rāda arhīva saturu sarakstā. |
| RAW un multivide | CR2, CR3, NEF, ARW, OGG, OPUS un M4B pieejamība ir atkarīga no Windows kodekiem. BLEND failā jābūt saderīgam iegultam sīktēlam. |

PDF un EPUB meklēšanā ar **F3** pārej uz nākamo atbilstību, ar **Shift+F3** uz iepriekšējo. Meklēšanas laukā vari lietot arī **Enter** un **Shift+Enter**. Ar **Esc** vispirms notīri meklēšanas lauku. Kad lauks ir tukšs, **Esc** aizver logu.

Visas 44 izmaiņas apkopotas [v2.2 pārbaudes sarakstā](docs/v2.2-checklist.md). Pilno testu komplektu uz izvēlētā monitora palaiž ar `./scripts/test.ps1 -DisplayName 'LG ULTRAWIDE'`. Laidiena failus lokāli sagatavo ar `./scripts/release.ps1 -FullSuite -DisplayName 'LG ULTRAWIDE'`. Skripts sagatavo ZIP, EXE, kontrolsummas un aprakstu angļu valodā. Publicēšana paliek manuāla.

</details>

### Salīdzini failus blakus

Uzved kursoru uz faila un nospied <kbd>Ctrl+Alt+P</kbd>. Atkārto to ar citu failu, lai atvērtu otru logu. Velc logus aiz virsrakstjoslas, lai novietotu tos blakus. Katram logam saglabājas savs mērogs, meklēšanas rezultāts un atskaņošanas pozīcija. Piespraužot to pašu failu vēlreiz, priekšplānā atgriežas tā logs. Ar <kbd>Esc</kbd> vispirms aizver meklēšanu vai lapas numura lauku, pēc tam aktīvo logu.

### Pielāgo priekšskatījumus

Atver **Iestatījumi → Pielāgot**. Pirmajā palaišanas reizē automātiski atveras **Pamācība**. Šeit vari to izlasīt vēlreiz.

<details>
<summary>Izskata un failu tipu ekrānattēli</summary>

| Izskats | Failu tipi |
| :---: | :---: |
| ![Zila akcenta krāsa, 18 px stūru rādiuss un 20% caurspīdīgums.](docs/assets/preferences/appearance-lv.png) | ![MP4 priekšskatījums ar 1080 px platumu, 250 ms aizturi un 40% skaļumu. Atskaņošana sākumā apturēta.](docs/assets/preferences/formats-lv.png) |

</details>

- **Izskats** ļauj izvēlēties krāsu, lietot Windows akcentu vai atjaunot rozā krāsu. Stūru rādiusu var mainīt no 4 līdz 32 px vai izslēgt noapaļošanu. Caurspīdīgumu var mainīt no 0 līdz 60%. Caurspīdīgajā tēmā mainās fona tonējums. Citās tēmās audio un video logi paliek necaurspīdīgi.
- **Failu tipi** ļauj atrast paplašinājumu un izvēlēties priekšskatījuma platumu un aizturi. Audio un video var mainīt arī skaļumu un automātisko atskaņošanu. Punkts iezīmē mainītos formātus. **Atiestatīt** atjauno kopējos iestatījumus tikai izvēlētajam formātam. Lai izslēgtu formātu, izmanto papildu iestatījumus.
- **Lietotne** pēc noklusējuma reizi dienā pārbauda jaunāko stabilo laidienu GitHub. Arī pēc automātiskās pārbaudes izslēgšanas vari nospiest **Pārbaudīt tagad**. Lejupielāde sākas tikai pēc klikšķa uz **Atjaunināt**.
- **Eksportēt iestatījumus** saglabā INI kopiju ar īsinājumtaustiņiem, formātu iestatījumiem un izslēgto mapju ceļiem. **Importēt iestatījumus** pārbauda kopijas saturu un prasa apstiprinājumu pirms aizstāšanas. Palaišana kopā ar Windows šajā datorā nemainās.

### Atjaunini Desktop Hover

Kad pieejama jaunāka stabilā versija, spied **Atjaunināt** iestatījumu loga apakšā blakus GitHub, tēmas un valodas pogām vai atver **Pielāgot → Lietotne → Atjaunināt**. Abas pogas rāda vienu un to pašu lejupielādes progresu. Piemērā redzams simulēts laidiens.

<details>
<summary>Abu atjaunināšanas pogu ekrānattēli</summary>

| Iestatījumi | Pielāgot → Lietotne |
| :---: | :---: |
| ![Poga Atjaunināt atrodas pa kreisi no GitHub pogas.](docs/assets/preferences/update-settings-lv.png) | ![Cilnē Lietotne redzama pieejamā versija un poga Atjaunināt.](docs/assets/preferences/update-app-lv.png) |

</details>

Desktop Hover salīdzina lejupielādētā EXE versiju un SHA-256 kontrolsummu ar laidiena datiem, saglabā iestatījumus, aizver priekšskatījumus un restartējas. Iepriekšējā versija paliek tajā pašā mapē kā `DesktopHover.exe.previous`. Ja Windows nevar palaist jauno failu, lietotne atjauno iepriekšējo. Ja mapē nav rakstīšanas tiesību, lejupielādē failu no **GitHub Releases** un saglabā to mapē, kurā vari veikt izmaiņas.

### Ieskaties 7-Zip vai WinRAR arhīvā

Uzved kursoru uz `.7z`, `.rar` vai `.zip` faila, lai bez atarhivēšanas redzētu failu ceļus un nesaspiestos izmērus. Piemērā mapē ir viens fotoattēls. Lai to atrastu, piespraud logu ar <kbd>Ctrl+Alt+P</kbd>, nospied <kbd>Ctrl+F</kbd> un ieraksti `.png`.

<details>
<summary>Arhīva priekšskatījuma ekrānattēls</summary>

![Arhīvā Fjord.7z ir četri faili. Trešajā rindā redzams Photos/Fjord.png un tā izmērs baitos.](docs/assets/archives/lv.png)

</details>

Tabulā var apskatīt un meklēt līdz 4096 arhīva ierakstiem. 7z un RAR failiem lietotne izmanto Windows arhīvu lasītāju. Ja tas nav pieejams, lietotne meklē 7-Zip mapē `%ProgramFiles%\7-Zip`. Šifrēti failu saraksti, vairākās daļās sadalīti arhīvi un faili virs 512 MiB var nebūt pieejami.

### Izvēlies noapaļotus vai taisnus stūrus

Atver **Iestatījumi → Priekšskatījuma noteikumi → Noapaļoti stūri**. To pašu slēdzi atradīsi, ar labo pogu noklikšķinot uz teknes ikonas un atverot **Priekšskatījuma noteikumus**. Izmaiņas uzreiz redzamas gan logam, gan attēlam, arī piespraustā skatā. Oriģinālam un kopētajam attēlam stūri paliek neskarti.

<details>
<summary>Salīdzini noapaļotus un taisnus stūrus</summary>

| Noapaļoti · pēc noklusējuma | Taisni |
| :---: | :---: |
| ![Gan fotoattēlam, gan tā rāmim ir noapaļoti stūri.](docs/assets/hover-round.png) | ![Tas pats fotoattēls un rāmis ar taisniem stūriem.](docs/assets/hover-square.png) |

</details>

### Aplūko attēlu 100% mērogā

Piespraud fotoattēlu ar <kbd>Ctrl+Alt+P</kbd>. Šajā piemērā noklikšķini uz **38%** vai nospied <kbd>1</kbd>, tad pavelc attēlu, lai tuvāk apskatītu mājiņu. Noklikšķini uz **100%** vai nospied <kbd>0</kbd>, lai atkal redzētu visu ainavu.

<details>
<summary>Salīdzini attēlu loga izmērā un 100% mērogā</summary>

| Ietilpst logā · 38% | Faktiskais izmērs · 100% |
| :---: | :---: |
| ![Piespraustajā logā redzams viss Fjord.png attēls ar mājiņu ezera krastā saulrietā.](docs/assets/fit.png) | ![Tas pats attēls 100% mērogā. Tuvplānā redzama mājiņa un tās atspulgs.](docs/assets/actual.png) |

</details>

Ja ieskenēta lapa ir pagriezta sāniski, izmanto abas izliektās bultiņas rīkjoslā. Ar <kbd>Ctrl+R</kbd> pagriez priekšskatījumu pa labi, ar <kbd>Ctrl+Shift+R</kbd> pa kreisi. Sākotnējais fails paliek nemainīgs.

### Pārej uz citu failu

Piespraud priekšskatījumu ar <kbd>Ctrl+Alt+P</kbd>. Noklikšķini uz skaitītāja **3 / 7** vai nospied <kbd>Ctrl+K</kbd>. Ķeksītis rāda pašreizējo failu. Ieraksti `.png`, lai redzētu abus piemērā esošos attēlus, vai `#2`, lai uzreiz atlasītu `Fjord.png`. Ar <kbd>Enter</kbd> priekšskati atlasīto failu, ar <kbd>Esc</kbd> turpini lasīt `gallery.js`.

<details>
<summary>Failu saraksta ekrānattēls</summary>

![Sarakstā ir septiņi priekšskatāmi faili. Ar ķeksīti atzīmēts trešais fails gallery.js. Virs tā ir Coast.png un Fjord.png.](docs/assets/folder-lv.png)

</details>

### Atrodi vajadzīgo koda rindu

Kurā koda rindā minēts `Fjord.png`? Uzved kursoru uz `gallery.js`, piespraud priekšskatījumu ar <kbd>Ctrl+Alt+P</kbd>, tad nospied <kbd>Ctrl+F</kbd> un ieraksti `Fjord`. Ar <kbd>F3</kbd> vari pāriet uz nākamo atrasto vietu ielādētajā tekstā.

![Piespraustajā JavaScript priekšskatījumā otrajā rindā izcelts vārds Fjord. Ctrl+Alt+P piesprauž logu, un Ctrl+F atver meklēšanu.](docs/assets/showcase/find-lv.webp)

### Noklausies ieraksta fragmentu

Uzved kursoru uz audio vai video faila, lai sāktu atskaņošanu. Piespraud logu, lai turpinātu no tās pašas vietas, pārtītu ierakstu, mainītu skaļumu vai izslēgtu skaņu. Ar <kbd>atstarpes taustiņu</kbd> apturi un atsāc atskaņošanu, ar <kbd>Esc</kbd> aizver logu.

![Piespraustajā audio priekšskatījumā redzama laika josla, skaļuma slīdnis un skaņas izslēgšanas poga. Atstarpes taustiņš aptur un atsāk atskaņošanu, Esc aizver logu.](docs/assets/showcase/play-lv.webp)

### Ieskaties dokumentos un dizaina projektos

Uzved kursoru uz PDF dokumenta, lai redzētu pirmo lapu. Piespraud logu un šķir lapas ar <kbd>←</kbd> un <kbd>→</kbd> vai nospied <kbd>Ctrl+G</kbd>, lai ievadītu lapas numuru. Piespraustā Excel priekšskatījumā vari pārslēgt darblapas un ritināt tabulu.

![Piespraustajā North.pdf priekšskatījumā redzama otrā no četrām lapām. Ar bulttaustiņiem šķir lapas, ar Ctrl+G ievadi lapas numuru.](docs/assets/showcase/pages-lv.webp)

<details>
<summary>Word, Excel, PowerPoint un Photoshop piemēri</summary>

Ekrānattēlos redzami parauga faili pēc peles uzvešanas. Word rāda dokumenta fragmentu, bet Excel — pirmo redzamo darblapu. Abi izmanto izvēlēto tēmu. PowerPoint rāda slaidu attēlus, kas saglabā prezentācijas noformējumu. Apakšējā joslā redzams priekšskatījuma veids.

<table>
  <tr><th>Photoshop</th><th>Word</th></tr>
  <tr>
    <td><img src="docs/assets/photoshop-preview.png" width="360" alt="PSD apvienotā attēla priekšskatījums"></td>
    <td><img src="docs/assets/word-preview.png" width="360" alt="DOCX fragments ar virsrakstiem un tabulu"></td>
  </tr>
  <tr><th>Excel</th><th>PowerPoint</th></tr>
  <tr>
    <td><img src="docs/assets/excel-preview.png" width="360" alt="XLSX pirmā lapa ar saglabātām vērtībām"></td>
    <td><img src="docs/assets/powerpoint-preview.png" width="360" alt="PowerPoint slaids Desktop Hover melnajā un bordo noformējumā ar rozā akcentiem"></td>
  </tr>
</table>

</details>

### Izvēlies, kad rādīt priekšskatījumu

Atver **Iestatījumi → Priekšskatījuma noteikumi**. Piemērā zemāk turi <kbd>Shift</kbd>, lai skatītos video bez skaņas. Piespraud logu ar <kbd>Ctrl+Alt+P</kbd>, lai turpinātu skatīties izvēlētajā monitorā ar skaņu. Abās norādītajās mapēs un to apakšmapēs priekšskatījumi ir izslēgti.

<details>
<summary>Priekšskatījuma noteikumu ekrānattēls</summary>

![Priekšskatījuma noteikumos skaņa ieslēdzas pēc piespraušanas, izvēlēts Shift taustiņš un 2560 × 1080 monitors. Sarakstā ir divas izslēgtās mapes.](docs/assets/rules-lv.png)

</details>

### Tēmas un valodas

Noklikšķini uz teknes ikonas, lai atvērtu **Iestatījumus**. Ja priekšskatījumi parādās, kamēr virzi kursoru pāri citiem failiem, palielini **parādīšanās aizturi**. Sadaļā **Papildu iestatījumi** izvēlies atsevišķus failu formātus vai izslēdz visu kategoriju.

![Tumšajā tēmā izvēlēta 0,45 sekunžu aizture un 65 % skaļums. Gaišajā tēmā redzami attēlu, dokumentu, koda, audio un video slēdži.](docs/assets/showcase/settings-lv.webp)

Izvēlies **tumšo**, **gaišo** vai **caurspīdīgo** tēmu, Windows akcenta krāsu un kādu no **18 saskarnes valodām**. Pirmajā palaišanas reizē lietotne izmanto Windows saskarnes valodu.

<details>
<summary>Pilna izmēra ekrānattēli angļu valodā</summary>

<p align="center">
  <img src="docs/assets/settings-dark.png" width="900" alt="Tumšās tēmas iestatījumi ar lietotnes versiju, maināmām saīsnēm, Windows failu aprakstu slēdzi un pogu Atvērt kļūdu žurnālu">
</p>

<p align="center">
  <img src="docs/assets/settings-light.png" width="900" alt="Tas pats iestatījumu logs ar gaišām virsmām un rozā akcentiem">
</p>

### Kods, neatverot redaktoru

Nospied <kbd>Alt+Z</kbd>, lai garās rindas ietilptu piespraustajā logā. Piemērā atlasītais attēla nosaukums ekrānā aizņem divas rindas. Kopējot ar <kbd>Ctrl+C</kbd>, tas paliek vienā rindā.

![Atlasītais Fjord.png nosaukums otrajā koda rindā aizņem divas ekrāna rindas. Augšā pa labi redzama faila darbību izvēlne un piespraude.](docs/assets/reader-lv.png)

Atslēgvārdi, virknes, komentāri, skaitļi un citi elementi ir iekrāsoti. Koda krāsas pielāgojas izvēlētajai tēmai.

![C++ koda priekšskatījums tumšajā tēmā](docs/assets/code-dark.png)

![C++ koda priekšskatījums gaišajā tēmā](docs/assets/code-light.png)

| Audio | Ātrie iestatījumi |
| :---: | :---: |
| ![Audio priekšskatījums ar atskaņošanas informāciju](docs/assets/audio-preview.png) | ![Sistēmas teknes ikonas labā klikšķa izvēlne](docs/assets/tray-menu.png) |

<p align="center">
  <img src="docs/assets/image-preview.png" width="720" alt="Attēla priekšskatījums ar faila nosaukumu, izmēriem un faila lielumu">
</p>

[Par ekrānattēliem un ilustrācijām](docs/assets/README.md)

</details>

## Ikdienas vadība

Piespraustais priekšskatījums atjaunojas, kad mainās faila saturs. Nospied <kbd>F5</kbd>, lai pārlādētu failu un atjaunotu sarakstu pēc failu pievienošanas vai pārkārtošanas mapē. Abas globālās saīsnes vari mainīt iestatījumos.

<details>
<summary>Teknes izvēlne, failu atlase un piespraustie priekšskatījumi</summary>

Atver **Iestatījumi → Papildu iestatījumi**, lai izvēlētos atļautos failu formātus. **Atzīmēts ķeksītis atļauj priekšskatījumu, neatzīmēts to izslēdz.** Piemēram, `.jpg` neietekmē `.jpeg`. Pie katras sadaļas ir slēdzis, kas ir sinhronizēts ar galvenā loga kategorijas slēdzi. Izslēgta sadaļa aptur visus tās priekšskatījumus un saglabā individuālās izvēles. Formātus var meklēt, izvēles saglabājas uzreiz, bet **Atļaut visus formātus** noņem individuālos izņēmumus.

Piespraustais logs pamana izmaiņas failā un tam atbilstošajos Adobe priekšskatījuma failos. Nospied **F5**, lai pārlādētu failu no diska. Ciktāl to ļauj atjaunotais saturs, saglabājas tālummaiņa, attēla novietojums, ritināšanas pozīcija, izvēlētā Excel darblapa, PDF vai TIFF lapa, PowerPoint slaids, CSV atdalītājs un medija atskaņošanas pozīcija. Ja lapa ir izņemta, skatītājs izvēlas pieejamu lapu. Ja fails pazūd, logs paliek atvērts un ielādē failu, kad tas atkal ir pieejams.

Ja cita lietotne saglabāšanas laikā bloķē teksta failu, CSV, TSV vai arhīvu, piespraustais logs automātiski pārlādē failu, tiklīdz to atkal var nolasīt. Meklēšana atgriežas iepriekšējā vietā vai pie tuvākās atlikušās atbilstības. Ja CSV dati sadalīti nepareizās kolonnās, piespraustā loga rīkjoslā izvēlies **Atdalītājs → Semikols** vai citu atbilstošo atdalītāju.

Piespraustajā audio un video priekšskatījumā var pārtīt ierakstu, regulēt skaļumu un izslēgt skaņu. Caurspīdīgajā tēmā video virsma paliek necaurspīdīga, lai saglabātu sākotnējās krāsas.

Piespraustus Word OOXML dokumentus var ritināt tālāk par sākotnējo fragmentu (līdz 2000 satura blokiem). Excel OOXML failiem var izvēlēties redzamo darblapu, saglabājas kolonnu platumu proporcijas un var ritināt līdz 5000 rindām un kolonnai XFD. Saglabātie skaitļu formāti atbalsta datumus, laiku, ilgumu, procentus, decimāldaļas un valūtas, arī pielāgotos formātos. Neatbalstītiem formātiem, piemēram, parastajām daļām, rāda saglabāto skaitlisko vērtību. Tie ir vienkāršoti skatītāji bez formulu pārrēķina un pilnīgas Office maketa atveides. Peles ritenis ritina saturu, **Shift+ritenis** ritina Excel horizontāli, **Ctrl+ritenis** maina tālummaiņu.

Palielinot attēlu, PDF vai atbalstītu dizaina priekšskatījumu, lietotne no avota ielādē detalizētāku attēlu ar izšķirtspēju līdz 4096 pikseļiem katrā malā. Tālummaiņa un attēla novietojums saglabājas. Iegulta sīktēla detalizāciju nosaka tā saglabātā izšķirtspēja.

Izslēdz **Windows failu apraksti** iestatījumos, lai paslēptu Windows failu informācijas lodziņus pašreizējā Explorer vai darbvirsmas failu skatā, arī neatbalstītiem failiem. Šis iestatījums darbojas arī tad, kad priekšskatījumi ir iepauzēti. Aizejot no skata, ieslēdzot šo iestatījumu vai aizverot lietotni, vadīklas tiek atjaunotas atbilstoši Windows izvēlei. Neliels fona palīgprocess tās atjauno arī pēc galvenā procesa piespiedu apturēšanas; ja palīgprocess apstājas, lietotne to automātiski palaiž no jauna, kad lodziņi jāslēpj. Windows iestatījumi un Explorer priekšskatījuma sānu panelis netiek mainīti.

| Darbība | Rezultāts |
| --- | --- |
| Uzved peli uz atbalstīta faila | Pēc izvēlētās aiztures parādās priekšskatījums. |
| Aizvirzi peli no faila | Priekšskatījums aizveras un atskaņošana apstājas. |
| Kreisais klikšķis uz teknes ikonas | Atver vai atjauno esošo iestatījumu logu. Jauns logs atveras peles kursora monitorā. |
| Labais klikšķis uz teknes ikonas | Vari mainīt priekšskatījuma lielumu, aizturi, skaļumu, tēmu un palaišanu. Sadaļā **Priekšskatījuma noteikumi** maini skaņas režīmu, aktivizēšanas taustiņu vai monitoru. Mapju izņēmumus pārvaldi iestatījumos. |
| **Lejupvērstā bultiņa** | Samazina iestatījumus uz Windows uzdevumjoslu. Nospied loga pogu uzdevumjoslā, lai to atjaunotu. |
| **Augšupvērstā bultiņa** vai loga malas vilkšana | Maksimizē/atjauno logu vai pielāgo tā izmēru; iestatījumu kolonnas pielāgojas platumam. Loga pogas paliek redzamas arī ritinot. |
| Poga **×** | Aizver iestatījumu logu; Desktop Hover turpina darboties sistēmas teknē. |
| **Aizvērt lietotni** teknes izvēlnē | Pilnībā aizver Desktop Hover. |
| Izslēgts priekšskatījumu pārslēgs | Priekšskatījumi tiek apturēti, neaizverot lietotni. |
| **Ctrl+Alt+H** | Ieslēdz vai aptur priekšskatījumus pēc peles uzvešanas. |
| **Ctrl+Alt+P** vai **Piespraust pēdējo priekšskatījumu** teknes izvēlnē | Atver pēdējo priekšskatījumu atsevišķā logā, kas paliek atvērts arī pēc peles aizvirzīšanas. |

Iestatījumos nospied uz attiecīgās saīsnes, izvēlies taustiņu kombināciju un nospied **Saglabāt saīsni**. Ja kombinācija jau ir aizņemta, iepriekšējā saīsne paliek spēkā.

</details>

<details>
<summary>Taustiņu saīsnes, ritināšana un tālummaiņa</summary>

### Piespraustā priekšskatījuma vadība

| Darbība | Vadība |
| --- | --- |
| Turēt logu virs citiem | Nospied **Ctrl+T** vai klikšķini uz piespraudes virsrakstjoslā. Izvēle saglabājas, pāršķirot failus, līdz izslēdz šo režīmu vai aizver logu. |
| Atvērt failu, parādīt to mapē vai kopēt ceļu | Klikšķini uz **…** vai nospied **Shift+F10**. Vari atvērt failu, atlasīt to pārlūkā Explorer vai kopēt pilnu ceļu. Tekstu, kodu, Markdown un CSV failus atver Notepad, lai skriptus varētu lasīt, tos nepalaižot. Pārējos formātus atver Windows noklusējuma lietotnē. |
| Kopēt priekšskatījuma attēlu | Izvēlies **… → Kopēt priekšskatījuma attēlu**, lai nokopētu visu attēlu vai PDF lapu pašreizējā orientācijā, arī daļu ārpus loga. |
| Pāršķirt tās pašas mapes failus | Nospied **Alt+←** vai **Alt+→** vai klikšķini uz bultiņām blakus failu skaitītājam. **2 / 7** apzīmē otro no septiņiem pieejamajiem failiem. |
| Atrast failu pēc nosaukuma vai numura | Nospied **Ctrl+K** vai klikšķini uz skaitītāja. Ievadi vienu vai vairākas nosaukuma daļas, piemēram, `fjord .png`. Ar `#12` atlasi sākotnējā saraksta divpadsmito failu. Filtrējot numuri nemainās. |
| Izvēlēties atrasto failu | Noklikšķini uz faila vai pārvietojies ar **↑ / ↓** un **Page Up / Page Down**, tad nospied **Enter**. Ar **Esc** atcel izvēli. Nospiežot **F5** sarakstā, mapes saturs atjaunojas un meklējums saglabājas. |
| Pāršķirt PDF vai TIFF lapas un PowerPoint slaidus | Izmanto **← / →**, peles ritenīti vai pogas blakus lapu skaitītājam. Lai pārietu uz konkrētu lapu vai slaidu, nospied **Ctrl+G** vai noklikšķini uz lapu skaitītāja, ievadi numuru un nospied **Enter**. Izvēloties slaidu, automātiskā pārslēgšana apstājas. |
| Ritināt tekstu, kodu, Markdown vai tabulu | **↑ / ↓** ritina par vienu rindu, **Page Up / Page Down** — par vienu ekrānu. |
| Lasīt garas rindas | Nospied **Alt+Z** vai noklikšķini uz **Aplauzt rindas**. Tekstam un Markdown aplaušana ir ieslēgta pēc noklusējuma. Kodam tā sākotnēji ir izslēgta. Horizontāli ritini ar **Shift** un peles ritenīti, **← / →** vai ritjoslu. |
| Atlasīt un kopēt tekstu, kodu vai Markdown | Velc ar peli, veic dubultklikšķi uz vārda vai paplašini atlasi ar **Shift** un bulttaustiņiem. **Ctrl+A** atlasa ielādēto tekstu. Kopē ar **Ctrl+C** vai rīkjoslas pogu. |
| Meklēt ielādētajā tekstā vai tabulā | **Ctrl+F** atver meklēšanu. Ja vispirms atlasi vienas rindas fragmentu, meklēšanas laukā parādās atlasītais teksts. **Enter** vai **F3** pāriet uz nākamo atbilstību, **Shift+F3** — uz iepriekšējo. |
| Mainīt mērogu vai pārvietot attēlu | Izmanto **+ / −** vai **Ctrl+peles ritenīti**, lai mainītu mērogu. Palielinātu attēlu pārvieto velkot. Nospied **0** vai veic dubultklikšķi uz attēla, lai tas ietilptu logā. |
| Apskatīt attēlu 100% mērogā | Nospied **1** vai noklikšķini uz procentiem. Klikšķini vēlreiz, lai attēls ietilptu logā. Pieejams attēliem, kuru garākā mala nepārsniedz 32 767 pikseļus. Detalizētāku priekšskatījumu fonā ielādē līdz 4096 pikseļiem katrā malā. |
| Pagriezt priekšskatījumu | Ar **Ctrl+R** pagriez par 90° pa labi, ar **Ctrl+Shift+R** pa kreisi. Pagrieziens saglabājas, atsvaidzinot ar **F5** un šķirot PDF vai TIFF lapas. Cits fails atveras sākotnējā orientācijā. |
| Atskaņot vai apturēt | Nospied **atstarpes taustiņu** audio, video, animēta GIF vai slaidrādes priekšskatījumā. |
| Aizvērt | **Esc** vispirms aizver atvērto lapas numura lauku vai meklēšanu. Citādi tas aizver piesprausto logu. |

Failu skaitītājs parādās, ja mapē var priekšskatīt vismaz divus failus. Desktop Hover izmanto sākotnējā Explorer cilnē redzamo secību. Ja tā nav pieejama, lietotne kārto pēc nosaukuma, tāpēc `foto2` ir pirms `foto10`. Tā izlaiž apakšmapes, neatbalstītus un atslēgtus formātus, kā arī failus, kas pieejami tikai tiešsaistē.

Piespraužot saglabājas atskaņošanas vieta un pauzes stāvoklis vai pašreizējais PowerPoint slaids. Ja priekšskatījumā jau ielādēti visi slaidi, vari tos šķirt, kamēr PowerPoint fonā sagatavo augstākas izšķirtspējas attēlus.

Ar peles ritenīti attēlu pietuvina kursora vietā, un rīkjoslā redzams pašreizējais mērogs. Piespraustā loga izmēru var mainīt, un logu var maksimizēt. Pārslēdzot failus, tā izmērs un novietojums saglabājas. Atkārtoti piespraužot to pašu nemainīto failu, priekšplānā parādās esošais logs.

</details>

<details>
<summary>Iestatījumi, tēmas un visas 18 saskarnes valodas</summary>

### Iestatījumi

Iestatījumu loga apakšā atver **Priekšskatījuma noteikumi**. Nospied **F4**, lai atvērtu izvēlēto sarakstu. Ar bulttaustiņiem iezīmē vērtību, ar **Enter** apstiprini izvēli vai ar **Esc** to atcel. Šie taustiņi darbojas arī Excel darblapu sarakstā. Garākus sarakstus vari pāršķirt ar **Page Up** un **Page Down**.

| Noteikums | Darbība |
| --- | --- |
| Noapaļoti stūri | Vienlaikus noapaļo attēla un loga stūrus. Izslēdz, lai abi būtu taisni. Maksimizēts logs vienmēr aizpilda visu darba apgabalu. |
| Skaņa tikai pēc piespraušanas | Pēc kursora uzvešanas audio un video atskaņo bez skaņas. Piespraužot logu, atjaunojas izvēlētais skaļums. Automātisko atskaņošanu regulē atsevišķi. |
| Turēt, lai priekšskatītu | Izvēlies **Shift**, **Ctrl** vai **Alt**. Atlaižot taustiņu, priekšskatījums pazūd, bet piespraustais logs paliek atvērts. Sākotnēji taustiņš nav jātur. |
| Piespraustā loga monitors | Izvēlies monitoru pēc Windows piešķirtā nosaukuma un izšķirtspējas. Pēc noklusējuma vai tad, ja izvēlētais monitors ir atvienots, jauns logs atveras monitorā, kurā ir kursors. |
| Izslēgtās mapes | Izvēlētajās lokālajās mapēs un to apakšmapēs failus nevar priekšskatīt vai piespraust. **Izņemt no saraksta** atjauno priekšskatījumus, saglabājot visus failus. |

### Pārējie iestatījumi

| Iestatījums | Izvēles |
| --- | --- |
| Priekšskatījuma lielums | Izvēlies 480 × 360, 720 × 540, 1080 × 810 vai 1440 × 1080. Ar slīdni platumu var mainīt no 320 līdz 1600 pikseļiem ar 40 pikseļu soli. Priekšskatījums iekļaujas 4∶3 laukumā un saglabā faila satura proporcijas. |
| Parādīšanās aizture | 0, 0,25, 0,45, 0,75 vai 1,00 sekunde. Pie 0 nav papildu gaidīšanas; faila noteikšana un ielāde joprojām prasa laiku. |
| Slaidu maiņas intervāls | 1–10 sekundes PowerPoint prezentācijām. |
| Atskaņošanas skaļums | 0–100% audio un video failiem. 0% izslēdz skaņu. |
| Automātiska mediju atskaņošana | Sākt audio/video pēc peles uzvešanas vai atvērt pauzē un atskaņot piespraustajā logā. |
| Atkārtot video | Pēc beigām automātiski sākt video no jauna. Sākotnēji ieslēgts; pieejams iestatījumos un teknes izvēlnē. Pauze vai peles aizvirzīšana no parastā priekšskatījuma aptur atskaņošanu. Audio netiek atkārtots. |
| Ieslēgtie failu tipi | Atsevišķi ieslēdz vai izslēdz attēlu un GIF, dokumentu un dizaina projektu, teksta un koda, audio, video un mapju priekšskatījumus. |
| Windows failu apraksti | Pēc noklusējuma izslēgti. Ieslēdz, lai atļautu Windows failu aprakstus pārlūkā Explorer un darbvirsmā arī tad, kad priekšskatījumi ir apturēti. |
| Izskats | Tumšā, gaišā vai caurspīdīgā tēma. Izslēdz **Izmantot Windows akcenta krāsu**, lai atjaunotu savu krāsu vai noklusējuma rozā akcentu. |
| Animācijas | Ieslēgt vai izslēgt saskarnes kustību iestatījumos vai teknes izvēlnē. Sākotnēji ieslēgtas. |
| Mazu attēlu palielināšana | Ļauj attēlu, kas mazāks par priekšskatījuma robežām, parādīt palielinātu. |
| Palaišana kopā ar Windows | Automātiska palaišana pēc pierakstīšanās. |

**Saskarnes valodas:** English · Latviešu · Русский · 简体中文 · Deutsch · Español · Français · Português (Brasil) · Italiano · 日本語 · 한국어 · Українська · Lietuvių · Eesti · Suomi · Polski · Türkçe · Bahasa Indonesia. Pirmajā palaišanas reizē programma seko Windows saskarnes valodai. Iestatījumos var izvēlēties citu valodu.

Iestatījumi glabājas `%LOCALAPPDATA%\DesktopHover\settings.ini`. Automātiskās palaišanas izvēle glabājas atsevišķi pašreizējā lietotāja Windows reģistra `Run` atslēgā.

### Tēmas un sistēmas izskats

Ar tēmas pogu blakus valodas izvēlei vai teknes izvēlnē izvēlies tumšo, gaišo vai caurspīdīgo tēmu, Windows sistēmas tēmu, Mica vai Acrylic. Caurspīdīgā tēma izmanto Windows Acrylic izpludinājumu ar tumšu tonējumu; teksts, vadības elementi un priekšskatījuma attēli saglabājas necaurspīdīgi. Ja efekts nav atbalstīts, izmanto vienkrāsainu fonu. Iestatījumi atveras maināma izmēra lietotnes logā ar 1000 × 780 satura laukumu pie 100% mēroga, nepārsniedzot ekrāna robežas. Virsrakstjoslā logu var maksimizēt vai samazināt. Platā logā iestatījumi ir divās kolonnās, šaurā — vienā ritināmā kolonnā. Atkārtoti atverot esošo logu, saglabājas tā izmērs un maksimizētais stāvoklis. Slēdži stājas spēkā uzreiz, bet slīdņu izmaiņas saglabājas pēc 300 ms pauzes vai aizverot iestatījumus.

Iestatījumu logs atveras ar īsu uzpeldēšanu, pogas un slēdži reaģē plūstoši, bet kompaktā teknes izvēlne uzpeld no ikonai tuvākā stūra. Valodu izvēlnes pakāpeniski parādās, un arī priekšskatījumiem ir īsa parādīšanās kustība. Izslēdz **Animācijas** iestatījumos vai teknes izvēlnē, lai šos efektus noņemtu uzreiz; izvēle saglabājas. GIF, video un automātiskā slaidu maiņa turpina darboties kā iepriekš.

Tumšajā tēmā melnās un bordo virsmas papildina rozā akcenti. Uzvedot peli, mainās pogu teksta un ikonu krāsa, un tiek izmantota tava Windows kursora shēma.

</details>

## Atbalstītie faili

| Veids | Piemēri |
| --- | --- |
| Attēli un grafika | JPEG, PNG, GIF, TIFF, WebP, HEIC, AVIF, SVG |
| Audio un video | MP3, WAV, FLAC, MP4, MOV, MKV, WebM |
| Dokumenti un dizains | PDF, Word, Excel, PowerPoint, Photoshop, ar PDF saderīgi Illustrator faili |
| Teksts, kods un dati | Markdown, C++, JavaScript, Python, JSON, CSV, TSV |
| Arhīvi, parakstīti dokumenti un fonti | 7Z, RAR, ZIP, EDOC, ASiC-E, TTF, OTF |

Dažiem formātiem vajadzīgs Windows kodeks, saglabāts sīktēls vai atsevišķs priekšskatījuma fails. Office dokumentu saturs var būt vienkāršots. Lietotne nepārrēķina formulas un neizpilda makrosus.

<details>
<summary>Pilns formātu saraksts, nepieciešamās programmas un attēlošanas īpatnības</summary>

| Veids | Atpazītie formāti un piemēri |
| --- | --- |
| **Attēli** | JPG/JPEG/JFIF, PNG, BMP, GIF (arī animēti), TIFF, ICO, WebP, HEIC/HEIF, AVIF un Adobe DNG (vajadzīgs saderīgs Windows RAW dekodētājs). |
| **Audio** | MP3, WAV, WMA, M4A, AAC, FLAC, AIF/AIFF. |
| **Video** | MP4/M4V, MOV, AVI, WMV, MPG/MPEG, MKV, WebM, FLV/F4V; atskaņošanai vajadzīgs saderīgs Windows kodeks. |
| **Teksts un dati** | TXT, LOG, JSON, YAML, INI, TOML un citi konfigurācijas faili. |
| **Markdown** | Virsraksti, saraksti, rindkopas ar teksta aplaušanu un atsevišķi koda bloki izvēlētajā tēmā. |
| **SVG** | Vektoru figūras, līknes, grupas un krāsu pārejas ar caurspīdīgu fonu. |
| **7Z, RAR, ZIP, EDOC un ASiC-E** | Failu ceļi, mapes un nesaspiestie izmēri. Atbalstīti RAR4 un RAR5 arhīvi. Parakstītajos konteineros redzami ievietotie dokumenti. Apakšējā joslā redzams failu skaits, bet tabulā var apskatīt līdz 4096 ierakstiem. Atsevišķus formātus vari izslēgt sadaļā **Papildu iestatījumi → Dokumenti un dizaina projekti**. |
| **TTF un OTF** | Fonta saimes nosaukums un dažādu izmēru burtu paraugi, tostarp latviešu burti. |
| **CSV un TSV** | Tabula ar numurētām rindām un kolonnu burtiem. Piespraustajā logā pārej uz citām kolonnām ar **← / →** vai **Shift un peles ritenīti**. Uzved peli uz šūnas, lai izlasītu tekstu, kas tajā neietilpst. CSV failiem izvēlnē **Atdalītājs** var izvēlēties automātisku noteikšanu, komatu, semikolu vai tabulāciju. Automātiskā noteikšana atpazīst ar semikoliem atdalītus skaitļus, kuros decimāldaļai lietots komats. Manuālā izvēle saglabājas pēc **F5**. Piespraužot citu failu, atkal darbojas automātiskā noteikšana. |
| **Pirmkods** | C/C++, C#, JavaScript/TypeScript, Python, Java, Go, Rust, Kotlin, Lua, Dart, Swift, PHP, Ruby, SQL, HTML/XML/CSS un saistītie formāti. |
| **Skripti un projekta faili** | PowerShell, čaulas un batch skripti; Dockerfile, Makefile, CMakeLists.txt, README, LICENSE un izplatīti konfigurācijas faili ar punktu nosaukuma sākumā. |
| **PDF** | Pirmā lapa pēc peles uzvešanas; lapu pāršķiršana piespraustajā logā. Izmanto Windows 10/11 iebūvēto PDF atbalstu bez Adobe lietotnes vai sīktēlu nodrošinātāja. |
| **Photoshop** | PSD/PSB/PSDT apvienotais 8 bitu RGB/pelēktoņu attēls bez saspiešanas vai ar RLE, pielāgots priekšskatījuma izmēram. Saglabātos sīktēlus izmanto kā rezerves variantu. |
| **Word, Excel un PowerPoint** | DOCX, XLSX, PPTX, to veidnes un formāti ar makrosu atbalstu, kā arī PPSX/PPSM. Word un Excel vispirms mēģina attēlot dokumenta saturu izvēlētajā tēmā. Ja tas neizdodas, lietotne izmanto pieejamo sīktēlu. Atbalstītām prezentācijām PowerPoint var eksportēt slaidu attēlus. Pārējām lietotne izmanto saglabātu vai Windows nodrošinātu sīktēlu, ja tāds ir pieejams. |
| **Illustrator** | AI/AIT ar PDF saderīgu saturu rāda pirmo lapu izvēlētajā izmērā. EPS/EPSF/EPSI var izmantot saglabātu TIFF vai XMP priekšskatījumu, atbilstošu priekšskatījuma failu vai Windows sīktēlu. PostScript netiek izpildīts. |
| **Adobe maketu un animācijas projekti** | Tiek atpazīti INDD/INDT/INDB/IDML/INX, ICML/ICMT, XD, AEP/AEPX/AET/AETX, PRPROJ/PRTL, MOGRT/AEGRAPHIC, FLA/XFL/SWF un CHPROJ/PUPPET. **Vajadzīgs atbalstīts iegultais priekšskatījums, atbilstošs attēla/video priekšskatījuma fails vai Windows sīktēls.** SWF saturs netiek izpildīts. |
| **Citi Adobe projekti** | Captivate CP/CPT/CPTX/CPTL, Audition SESX, Dimension DN un Substance SBS/SBSAR/SPP/SSA/ALCH/SSG/SMOD izmanto atbalstītus saglabātos priekšskatījumus, atbilstošus attēla/video priekšskatījuma failus vai Windows sīktēlus. Slēgto projektu formātu ainas un montāža netiek atveidota. |
| **Citi dokumenti** | Vecajiem DOC/XLS/PPT un to veidnēm, kā arī XLSB nepieciešams Windows sīktēlu atbalsts. ODT/ODS/ODP var izmantot arī failā saglabāto PNG sīktēlu. |

Paplašinājums nosaka priekšskatījuma veidu, bet **faktiskā attēlu atvēršana un audio/video atskaņošana ir atkarīga no datorā uzstādītajiem Windows kodekiem**. Pilnie paplašinājumu saraksti ir [MediaFiles.cs](src/Preview/MediaFiles.cs), [TextPreviewContent.cs](src/Preview/TextPreviewContent.cs), [AdobeProjectFiles.cs](src/Preview/Documents/AdobeProjectFiles.cs) un [DocumentPreviewContent.cs](src/Preview/Documents/DocumentPreviewContent.cs).

Dokumenti ielādējas fonā; aizvirzot peli, ielāde tiek atcelta. Iebūvētajiem lasītājiem nav vajadzīga Office vai Adobe lietotne; lielas izšķirtspējas eksportam ar pašu PowerPoint vajadzīga instalēta PowerPoint darbvirsmas lietotne. Windows sīktēlu pieejamība ir atkarīga no datorā uzstādītā atbalsta; ja derīga priekšskatījuma nav, lietotne parāda paskaidrojumu.

Atbalstītie Photoshop apvienotie attēli un ar pašu PowerPoint eksportētie slaidi izmanto iestatīto priekšskatījuma izmēru, saglabājot proporcijas, arī bez **mazu attēlu palielināšanas**. PowerPoint tēmas, fontus, fonus un formas saglabā īsts slaida attēls; slaidus nepārzīmē no daļēja XML satura. Ja iespējams nolasīt tikai mazu saglabāto sīktēlu, tā palielināšana neatjauno trūkstošās detaļas.

Word un Excel OOXML fragmenti (`.docx`, `.xlsx` un to makro/veidņu varianti) pielāgo lapas fonu, tekstu, tabulu līnijas un galvenes lietotnes tumšajai vai gaišajai tēmai. Tēmas maiņa atjauno arī atvērtu piesprausto priekšskatījumu, saglabājot tālummaiņu. Word dokumentā ievietotie attēli saglabā sākotnējās krāsas. Vecāko Office formātu un rezerves sīktēlu krāsas nosaka Windows vai pats dokuments.

Eksports ar pašu PowerPoint darbojas PPTX/POTX/PPSX failiem, ja PowerPoint ir instalēts un pašlaik nav atvērts. Tas atver pagaidu kopiju tikai lasīšanai bez redzama loga. No šīs kopijas izņem slēptos OLE metadatus, arī think-cell datus; redzamajiem OLE objektiem izmanto saglabātos attēlus. Oriģinālā prezentācija netiek mainīta. Makrosi, ActiveX un saistītie ārējie resursi joprojām netiek atbalstīti. Ja PowerPoint jau ir atvērts, izmanto saglabāto/Windows priekšskatījumu, nepieslēdzoties esošajai sesijai. Prezentācijas izmanto izvēlēto priekšskatījuma lielumu arī tad, ja pieejams tikai sīktēls. Sākumā var parādīties saglabātais sīktēls, pēc tam eksportētie slaidi tiek rādīti, tiklīdz tie ir gatavi, negaidot visu prezentāciju. Apakšējā josla rāda ielādes progresu vai eksporta nepieejamības iemeslu. Aizvirzot peli, priekšskatījums aizveras uzreiz. Kad vairs nav atvērts neviens priekšskatījums, kam vajadzīgs šis eksports, Desktop Hover pieprasa tā atcelšanu. Eksporta laikā atcelšanas pieprasījumu pārbauda starp slaidiem.

Attēli un GIF ielādējas fonā. Sesijas kešatmiņā glabājas līdz astoņiem nekustīgiem attēliem vai atsevišķām TIFF lapām (kopā 48 MiB atkodētu pikseļu) un līdz četriem slaidu komplektiem (kopā 128 MiB PNG datu). Mazākam priekšskatījumam var izmantot jau ielādētu lielāku tās pašas lapas attēlu vai slaidu komplektu. Ja mainās faila lielums vai pēdējo izmaiņu laiks, saturu ielādē no jauna. Failu meklēšanai lietotne izmanto atsevišķu mapes indeksu, kas seko nosaukumu izmaiņām un atbalsta mapes ar vairāk nekā 20 000 ierakstiem.

PDF atveidošana notiek atsevišķā palīgprocesā ar laika ierobežojumu. Aizvirzot peli no faila, parastā priekšskatījuma ielāde tiek atcelta un palīgprocess apturēts, lai neatverams PDF nebloķētu lietotni. Piespraud PDF, lai pāršķirtu tā lapas.

</details>

<details>
<summary>Kā sagatavot Adobe projekta priekšskatījumu</summary>

### Adobe attēlu un video priekšskatījumi

Illustrator darbu var atveidot tieši, ja tas saglabāts ar **Create PDF Compatible File**. Citiem Adobe failiem lasītāji meklē skaidri nosauktus PNG/JPEG priekšskatījumus un XMP sīktēlus, arī ZIP metadatos un ar gzip saspiestos Premiere projekta metadatos ar ierobežotu apjomu. Tiek izvēlēts lielākais izmantojamais saglabātais attēls. EPS faili ar DOS bināro galveni var izmantot iegulto TIFF priekšskatījumu.

Ja projektā nav derīga iegultā priekšskatījuma, eksportē attēlu vai video tajā pašā mapē un nosaukumā pievieno `.preview`. Piemēram, `Reklama.aep` var izmantot `Reklama.preview.mp4` vai `Reklama.preview.png`. Der arī `Reklama.aep.preview.mp4`; šim pilnajam nosaukumam ir priekšroka. Šādi nosauktiem priekšskatījuma failiem ir priekšroka pār iegulto attēlu; projekta avota video netiek atskaņots gatavās kompozīcijas vietā.

Priekšskatījuma faili atbalsta MP4/MOV/WebM/M4V/AVI/WMV video un PNG/JPG/JPEG/WebP/BMP attēlus. Video ievēro izvēlēto skaļumu un apstājas, aizvirzot peli no projekta. Apakšējā joslā saglabājas projekta nosaukums un norāde **Priekšskatījuma fails**. Pēc projekta izmaiņām priekšskatījums jāeksportē no jauna. Attēlu robeža ir 64 MiB un 40 miljoni pikseļu, video — 512 MiB. Lielāks projekts joprojām var izmantot šādu priekšskatījumu, jo projekta saturs netiek parsēts.

</details>

<details>
<summary>Failu lieluma ierobežojumi un neatbalstītais saturs</summary>

### Pašreizējās robežas

- Priekšskatījumi darbojas ar **lokāli pieejamiem failiem**. Tīkla mapes, piesaistīti tīkla diski un tikai mākonī pieejami faili tiek izlaisti.
- Teksta, koda un Markdown failiem nolasa līdz **256 KiB** un **300 avota rindām**. Rindā pēc peles uzvešanas rāda līdz **500 pozīcijām**, piespraužot līdz **4096**, ieskaitot tabulācijas atstarpes. Apakšējā josla rāda ielādēto rindu skaitu. Ja priekšskatījums ir saīsināts, redzams arī ielādētās daļas apjoms un faila kopējais izmērs. Atlase un meklēšana aptver ielādēto tekstu. No Markdown kopē redzamo tekstu, arī virsrakstus un sarakstu aizzīmes.
- Sintakses krāsas nodrošina pamata leksiska analīze. Kods netiek izpildīts vai rediģēts.
- HTML tiek rādīts kā pirmkods. SVG priekšskatījums atbalsta statiskos zīmēšanas elementus lokālos failos līdz 2 MiB. Skripti, ārējie resursi, iegultie attēli, filtri un stilu lapas tiek izlaisti.
- Dokumentu/projektu satura nolasīšanai ir **512 MiB** faila robeža; Adobe priekšskatījuma failiem ir iepriekš norādītie atsevišķie ierobežojumi. ZIP pakotnēm ierobežots arī ierakstu, XML un iegulto attēlu apjoms; šifrēts, bojāts vai pārāk liels saturs var nebūt pieejams.
- PDF rāda pirmo lapu pēc peles uzvešanas un ļauj pāršķirt lapas piespraustajā logā. Rediģēšana un paroles ievade nav paredzēta. Failiem, kuri prasa paroli, bojātiem PDF un neatbalstītam saturam priekšskatījums var nebūt pieejams.
- Word un Excel priekšskatījumi ir fragmenti, ne precīzi drukas maketi. Piespraustajā Word skatā var ritināt līdz 2000 satura blokiem. Excel priekšskatījums pēc peles uzvešanas rāda pirmās redzamās darblapas sākumu (līdz 8 kolonnām/30 rindām); piespraustajā skatā var pārslēgt redzamās darblapas un ritināt abos virzienos līdz kolonnai XFD. Piespraustajam Excel ir 5000 rindu un 100 000 šūnu robeža, ievērojot arī pakotnes/XML ierobežojumus. Par saīsinātu saturu tiek parādīts paziņojums. Excel rāda saglabātās vērtības vai formulas tekstu; formulas un makrosi netiek izpildīti, ārējās saites netiek ielādētas. Nolasītās Office pakotnes daļas un apstrādātais saturs tiek glabāts ritināšanas kešatmiņā, avota failus neturot atvērtus.
- Atbalstītās PowerPoint prezentācijās slaidi mainās iestatītajā 1–10 sekunžu intervālā; animācijas un pārejas netiek atskaņotas. Ja pilns slaidu eksports nav pieejams, tiek lietots saglabātais/Windows priekšskatījums. Eksportam ar pašu PowerPoint ir 60 sekunžu, 200 slaidu un 64 MiB atveidoto PNG attēlu robeža.
- Photoshop apvienotā attēla nolasīšana ierobežota līdz **40 miljoniem pikseļu**, 8 bitu RGB/pelēktoņiem un nesaspiestam/RLE saturam. Citiem krāsu režīmiem, bitu dziļumiem un ZIP saspiešanai vajadzīgs saglabāts vai Windows sīktēls. Slāņi netiek rekonstruēti, krāsu profili netiek piemēroti. Adobe projekta atpazīšana negarantē iegulta attēla esamību. After Effects/Premiere montāžai, Animate animācijām, 3D ainām un citiem slēgto formātu projektiem vajadzīgs saglabāts priekšskatījums vai eksportēts priekšskatījuma fails; pilna projektu atveidošana nav paredzēta.
- Saglabātais priekšskatījums vai Windows sīktēls var atspoguļot agrāku saglabāšanas brīdi. Tā izšķirtspēja ir atkarīga no avota; var palīdzēt projekta saglabāšana ar ieslēgtu priekšskatījumu.
- Uzvedot peli uz animēta GIF, tas atskaņojas ar failā saglabātajām kadru aizturēm un atkārtojumu skaitu. Peles kustība vienas ikonas robežās atskaņošanu nepārstartē. Vairāklapu TIFF pēc peles uzvešanas rāda pirmo lapu, bet piespraustajā logā var pāršķirt arī pārējās. Citiem vairākkadru attēlu formātiem redzams viens kadrs.
- Attēli virs **100 MiB** vai **100 miljoniem pikseļu** tiek izlaisti. GIF papildus ir **2000 kadru** un **100 miljonu pikseļu summas visu kadru taisnstūros** robeža. Ja GIF kadra aizture nav norādīta vai ir ļoti īsa (0–10 ms), izmanto 100 ms.
- Priekšskatījums pēc peles uzvešanas nepārņem tastatūras fokusu. Piespraustajā logā ir navigācijas un atskaņošanas pogas; neviens režīms nerediģē avota failu.

</details>

## Būvēšana no pirmkoda

Izmanto Windows 10 vai 11 ar .NET Framework 4.8. Repozitorija saknes mapē palaid [`.\build.ps1`](build.ps1), pēc tam [`.\scripts\test.ps1`](scripts/test.ps1), lai veiktu regresijas pārbaudes.

<details>
<summary>Būvēšana, pārbaudes un repozitorija struktūra</summary>

Lietotne izmanto C#, Windows Forms saskarnei, WPF mediju atskaņošanai un attēlu atvēršanai, kā arī Windows Shell/UI Automation faila noteikšanai zem peles kursora. Nav NuGet pakotņu atjaunošanas soļa vai `.sln`/`.csproj` būvēšanas projekta.

Būvēšanai izmanto Windows 10/11 ar .NET Framework 4.8. PDF atbalsts atsaucas uz operētājsistēmas `System32\WinMetadata` failiem un ietvara `System.Runtime.dll` / `System.Runtime.WindowsRuntime.dll`; Windows SDK uzstādīšana nav vajadzīga.

```powershell
git clone https://github.com/LaxZo/DesktopHover.git
cd DesktopHover
powershell -ExecutionPolicy Bypass -File .\build.ps1
.\DesktopHover.exe --settings
```

`build.ps1` palaiž [scripts/build.ps1](scripts/build.ps1), kas izmanto 64 bitu .NET Framework C# kompilatoru:

```text
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe
```

Pirms izpildfaila aizstāšanas aizver palaisto kopiju vai norādi citu izvades vietu ar `-OutputPath`.

Regresijas pārbaudes palaid Windows darbvirsmas sesijā:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\test.ps1
```

Pārbaudes aptver ielādi fonā un atcelšanu, skata saglabāšanu pēc atjaunošanas, dzēsta faila atgriešanos, video krāsas, Office navigāciju un kešatmiņu, GIF atskaņošanu, iestatījumu mērogošanu un saglabāšanu, mapju indeksu, PDF navigāciju, mediju pauzi un saīsnes. Testiem ir katram procesam atsevišķi lietotnes signāli, tāpēc aizvēršanas tests nevar aizvērt palaisto portatīvo lietotni. Parauga faili un ekrānattēli nonāk Git ignorētajā `.verification` mapē. `-BuildOnly` tikai kompilē pārbaudes, tās nepalaižot.

Testu skripts brīdina, ja portatīvās lietotnes un pirmkoda versijas atšķiras. Ar `.\build.ps1` atjaunini izpildfailu, kuru izmanto uzstādīšanas skripts. Lai pēc testu kompilēšanas palaistu tikai stabilitātes pārbaudes, izmanto `.\.verification\Regression.exe .\.verification\stability stability`.

Lai atsevišķi pārbaudītu failu pāršķiršanu, Markdown izkārtojumu un atskaņošanas turpināšanu, palaid `.\.verification\Regression.exe .\.verification\version17 version17`.

Lai pārbaudītu rindu aplaušanu, ritināšanu, atlasi, kopēšanu un meklēšanu, palaid `.\.verification\Regression.exe .\.verification\reader reader`. Šīs pārbaudes izmanto testa buferi un saglabā Windows starpliktuves saturu.

Lai pārbaudītu priekšskatījuma noteikumus, piespraustā loga vadību un darbības ar failiem, palaid `.\.verification\Regression.exe .\.verification\rules rules`. Pārbaudes saglabā kopējamos datus un palaišanas pieprasījumus testa atmiņā.

Lai pārbaudītu nolaižamo sarakstu animāciju, tastatūras vadību, novietojumu pie ekrāna malām, ritināšanu un noteikumu maiņu teknes izvēlnē, palaid `.\.verification\Regression.exe .\.verification\pickers pickers`.

Lai pārbaudītu meklēšanu pēc faila nosaukuma vai numura, pazudušus failus, iestatījumu maiņu un 10 000 parauga nosaukumu sarakstu pie 150 % mēroga, palaid `.\.verification\Regression.exe .\.verification\file-picker file-picker`.

### Repozitorija struktūra

```text
DesktopHover/
├── src/
│   ├── App/                 # Palaišana, iestatījumi un tulkojumi
│   ├── UI/                  # Iestatījumu logs, teknes izvēlne un stils
│   ├── Preview/             # Priekšskata logs, attēli, mediji un teksts
│   │   └── Documents/       # PDF/Office/Adobe lasītāji un arhīvu pārbaude
│   └── Windows/             # Explorer integrācija un dokumentu palīgprocesi
├── assets/                  # Lietotnes ikona un README logotips
├── scripts/                 # Būvēšanas un uzstādīšanas skripti
├── tests/                   # Regresijas testi un parauga failu ģeneratori
├── docs/assets/             # Ekrānattēli un to izcelsmes apraksts
├── docs/i18n/               # Īsas pamācības vēl 16 valodās
├── DesktopHover.exe         # Portatīvā lietotne
├── build.ps1                # Palaiž scripts/build.ps1
├── Install.ps1              # Palaiž scripts/Install.ps1
├── README.md
└── README.lv.md
```

Programmas dzīves ciklam sāc ar `src/App/Program.cs`, priekšskatījumiem — ar `src/Preview/PreviewWindow.cs`. Būve iekļauj C# failus no `src` un iegulst `assets/DesktopHover.ico`. Saknes skripti saglabā iepriekš aprakstītās komandas; pagaidu pārbaudes faili un lokālie Graphify dati Git repozitorijā netiek iekļauti.

</details>

<details>
<summary>Koda uzbūve un palaišanas parametri</summary>

| Fails | Atbildība |
| --- | --- |
| [scripts/build.ps1](scripts/build.ps1), [scripts/Install.ps1](scripts/Install.ps1) | Būvēšana un uzstādīšana; saknes skripti nodod tiem parametrus. |
| [Program.cs](src/App/Program.cs) | Programmas dzīves cikls, teknes ikona, aizture un automātiskā palaišana. |
| [ReleaseChecker.cs](src/App/ReleaseChecker.cs) un [AppUpdate.cs](src/App/AppUpdate.cs) | GitHub laidienu pārbaude, lejupielādes progress, faila pārbaude, instalēšana un restartēšana. |
| [ShellResolver.cs](src/Windows/ShellResolver.cs) | Faila noteikšana zem peles darbvirsmā vai Explorer. |
| [ShellInfoTipSuppressor.cs](src/Windows/ShellInfoTipSuppressor.cs), [InfoTipRestoreGuard.cs](src/Windows/InfoTipRestoreGuard.cs) | Slēpj Windows failu aprakstus aktīvajā failu skatā arī tad, kad priekšskatījumi ir apturēti. Aprakstus atjauno, kad pele atstāj skatu, lietotājs tos ieslēdz vai lietotne beidz darbu, arī pēc negaidītas aizvēršanās. |
| [PreviewWindow.cs](src/Preview/PreviewWindow.cs) | Priekšskatījuma izkārtojums, zīmēšana un satura pārslēgšana. |
| [AnimatedGif.cs](src/Preview/AnimatedGif.cs) | GIF kadru aiztures, atkārtošana, ierobežota ielāde un kadru salikšana ar Windows atbalstu. |
| [MediaPlayback.cs](src/Preview/MediaPlayback.cs) | Audio un video atskaņošana. |
| [TextPreviewContent.cs](src/Preview/TextPreviewContent.cs) | Ierobežota teksta nolasīšana, kodējumi un sintakses marķieri. |
| [DocumentPreviewContent.cs](src/Preview/Documents/DocumentPreviewContent.cs), [DocumentArchiveGuard.cs](src/Preview/Documents/DocumentArchiveGuard.cs) | Dokumentu veidi, robežas un ZIP struktūras pārbaude. |
| [OfficePreviewReader.cs](src/Preview/Documents/OfficePreviewReader.cs), [AdobePreviewReader.cs](src/Preview/Documents/AdobePreviewReader.cs) | Dokumentu satura un projektu iegulto attēlu nolasīšana. |
| [PdfPreviewReader.cs](src/Preview/Documents/PdfPreviewReader.cs) | PDF lapu atveidošana ar Windows.Data.Pdf. |
| [DocumentPreviewWorker.cs](src/Windows/DocumentPreviewWorker.cs) | Kopīgs PDF/PowerPoint/sīktēlu palīgprocess ar atcelšanu, laika un izvades robežām. |
| [PowerPointPreviewReader.cs](src/Preview/Documents/PowerPointPreviewReader.cs) | Slaidu eksports ar pašu PowerPoint, stilu saglabāšana un kešatmiņa. |
| [ShellThumbnailProvider.cs](src/Windows/ShellThumbnailProvider.cs) | Windows sīktēlu iegūšana kopīgajā dokumentu palīgprocesā. |
| [SettingsWindow.cs](src/UI/SettingsWindow.cs), [TrayMenu.cs](src/UI/TrayMenu.cs) | Iestatījumi un ātrā izvēlne. |
| [Brand.cs](src/UI/Brand.cs), [Localization.cs](src/App/Localization.cs) | Tēmu krāsas, ikonas un tulkojumi. |
| [AppSettings.cs](src/App/AppSettings.cs) | Iestatījumu validācija un saglabāšana. |

```powershell
.\DesktopHover.exe --settings
.\DesktopHover.exe --enable-startup
.\DesktopHover.exe --disable-startup
```

Automātiskās palaišanas parametri reģistrē vai noņem izpildītās kopijas ceļu. Ja parasti izmanto uzstādīto kopiju, izmanto to arī šīm komandām. Atkārtota programmas palaišana atver jau strādājošās lietotnes iestatījumus.

</details>

## Ja kaut kas nedarbojas

Ja priekšskatījums neparādās, pārbaudi, vai teknē ir lietotnes ikona, priekšskatījumi ir ieslēgti un fails ir pieejams bezsaistē. Plašāku informāciju atradīsi iestatījumos, izvēloties **Atvērt kļūdu žurnālu**.

<details>
<summary>Biežākās problēmas, diagnostika un lietotnes noņemšana</summary>

Programmas versija ir redzama iestatījumu galvenē, teknes ikonas aprakstā un EXE faila rekvizītos. Kļūdu informācija tiek saglabāta lokāli failā `%LOCALAPPDATA%\DesktopHover\logs\desktop-hover.log`, ar divām iepriekšējām kopijām un 1 MiB robežu katram failam. Ziņojot par kļūmi, norādi versiju un attiecīgo žurnāla ierakstu; kļūdu tekstā var būt failu ceļi. Lai to izlasītu, iestatījumos izvēlies **Atvērt kļūdu žurnālu**.

| Problēma | Ko pārbaudīt |
| --- | --- |
| Uzvedot peli, nekas nenotiek | Pārbaudi, vai lietotne darbojas, priekšskatījumi ir ieslēgti un fails ir lokāls un atbalstīts. Izmanto Windows darbvirsmu vai File Explorer. |
| Mākoņa fails netiek rādīts | Vispirms padari failu pieejamu bezsaistē. Peles uzvešana nesāk tā lejupielādi. |
| Audio vai video neatskaņojas | Pārbaudi skaļumu un Windows kodeku atbalstu. Atpazīts paplašinājums negarantē atskaņošanu. |
| Teksts ir nogriezts | Lieli faili un garas rindas tiek apzināti saīsināti. Pilnam saturam atver failu redaktorā. |
| PDF nav priekšskatījuma | Pārbaudi, vai fails ir lokāls, nepārsniedz 512 MiB un ir atverams bez paroles. Bojāti vai neatbalstīti PDF var nebūt pieejami; Adobe uzstādīšana nav vajadzīga. |
| Adobe projektam nav priekšskatījuma | Saglabā Illustrator failu ar PDF saderību, ieslēdz priekšskatījumu saglabāšanu InDesign vai blakus projektam eksportē atbilstošu `.preview.png`/`.preview.mp4`. Skati sadaļu par Adobe attēlu un video priekšskatījumiem. |
| Vecam Office failam nav priekšskatījuma | Saglabā failu ar iegultu priekšskatījumu vai izmanto saderīgu Windows sīktēlu nodrošinātāju. Atpazīts paplašinājums negarantē satura nolasīšanu. |
| Dokuments izskatās citādi nekā redaktorā | Apakšējā joslā norādīts vienkāršots saturs. Pilnai formatēšanai un visām lapām vai slaidiem atver sākotnējo lietotni. |
| Iestatījumi ir samazināti | Atjauno logu no Windows uzdevumjoslas vai ar kreiso klikšķi uz teknes ikonas. |
| Pēc **×** nospiešanas lietotne joprojām darbojas | Šī poga aizver iestatījumus un atstāj priekšskatījumus ieslēgtus. Lai izietu pilnībā, ar labo klikšķi uz teknes ikonas izvēlies **Aizvērt lietotni**. |

Lai noņemtu uzstādīto kopiju, izslēdz **Palaist kopā ar Windows**, aizver lietotni un izdzēs `%LOCALAPPDATA%\DesktopHover`. Šīs mapes dzēšana noņem arī saglabātos iestatījumus.

</details>

## Atsauksmes un ieguldījums

[Ziņo par kļūdu vai iesaki iespēju](https://github.com/LaxZo/DesktopHover/issues). Norādi Windows versiju, faila veidu, iestatījumus un darbības, kas izraisa problēmu. Noder arī neliels parauga fails bez privātas informācijas.

Piedaloties izstrādē, apraksti mainīto uzvedību, pārbaudi būvi ar `build.ps1` un saskarnes izmaiņām pievieno ekrānattēlus.

## Licence

Desktop Hover ir pieejams ar [MIT licenci](LICENSE). Autortiesības © 2026 LaxZo.

Drīkst lietot, pārveidot un izplatīt, arī komerciāli un slēgta koda projektos, saglabājot autora un licences paziņojumus. Programmatūra tiek nodrošināta bez garantijas. Izplatot pirmkodu vai izpildfailu, pievieno `LICENSE` un [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md); instalētājs tos kopē līdzās lietotnei. GitHub pogā izmantots GitHub Octicons logo ar MIT licenci.
