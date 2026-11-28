# MeetingNotes – Egyéni címkék és kategóriák (W02)

Webalkalmazás-fejlesztés, WEBALK-T-LA60 · Nagy Martin László (D5QD9Q)

A bejelentkezett felhasználó saját címkéket hozhat létre, átnevezheti őket, és több címkét is rendelhet ugyanahhoz a megbeszéléshez. A címkére kattintva a hozzárendelés megszüntethető. Az Áttekintés és az Átiratok és összesítők nézetben a lista részleges címkenévre is szűrhető.

![Új címke létrehozása a Saját címkék részen.](kepernyokepek/03-cimke-letrehozasa.png)

![Meglévő címke átnevezése a Saját címkék részen.](kepernyokepek/04-cimke-atnevezese.png)

![A projekt címke csak a Projektindító megbeszéléshez van hozzárendelve.](kepernyokepek/01-cimke-hozzarendelese.png)

![A „proj” szűrésre csak a Projektindító jelenik meg.](kepernyokepek/02-szures-cimke-szerint.png)

## Helyi indítás Windows alatt

Az ellenőrzéshez .NET 10 SDK-t (10.0.301), a statikus klienshez Python 3-at (3.13.15) használtam. A parancsokat a repó gyökeréből kell futtatni.

1. Nyisd meg Visual Studióban a `MeetingNotesAPI_NET10/MeetingNotesAPI.slnx` megoldást. Engedélyezd a NuGet-csomagok visszaállítását, válaszd a **MeetingNotesAPI - Visual Studio** profilt, majd nyomj F5-öt. Az API állapota a `http://localhost:5200/api/health/live` címen ellenőrizhető. Parancssorból ugyanez a profil az alábbi paranccsal indul.

   ```powershell
   dotnet run --project MeetingNotesAPI_NET10/MeetingNotesAPI --launch-profile "MeetingNotesAPI - Visual Studio"
   ```

2. Hozz létre helyi tesztfiókot a `MeetingNotesAPI_NET10/MeetingNotesAPI/09_UJ_FELHASZNALO.bat` futtatásával. Az interaktív program bekéri az e-mail-címet és a jelszót. A helyi felhasználók, megbeszélésrekordok és címkék alapértelmezett adatbázisa az API projekt `private/meetingnotes-auth.sqlite` fájlja.
3. Indítsd el a `MeetingNotes_HTML5/START_HTML5.bat` fájlt. Nyisd meg a `http://localhost:5500` címet, és lépj be a tesztfiókkal. A kliens a `js/config.js` alapján ugyanazon a gépnéven, az 5200-as porton éri el az API-t.
4. Az **Áttekintés → Saját címkék** részen hozz létre egy `projekt` címkét. Ha van saját megbeszélésed, a sorában a **+ projekt** gombbal rendeld hozzá. Írd be a szűrőbe, hogy `proj`, majd töröld a szűrőt. Átnevezés után a már hozzárendelt címke az új néven jelenik meg.

Új fióknál üres a megbeszéléslista. Az alapalkalmazás hangfeltöltéssel hoz létre megbeszélést, ehhez futó OmegaAI szükséges. A Windowsos telepítés, a modellindítás és a közös API-kulcs beállítása az [OmegaAI útmutatóban](OmegaAI_Install_API/README_HU.md) szerepel. Helyi alapcíme `http://127.0.0.1:8768`. A közös kulcs helye a .NET szerveren a `private/meetingnotes.secrets.json`. A meglévő megbeszélések címkézése és az alábbi automatikus teszt az OmegaAI leállított állapotában is működik.

## A saját módosítások

| Fájl az API vagy a HTML5 kliens mappájában | Feladat |
|---|---|
| `Identity/MeetingTag.cs`, `Identity/MeetingTagAssignment.cs` | Felhasználói címke és a megbeszéléshez rendelése. |
| `Identity/MeetingNotesAuthDbContext.cs`, `Program.cs` | SQLite-táblák és egyedi kulcsok. Meglévő helyi adatbázis indításkor megkapja az új táblákat. |
| `Controllers/TagsController.cs` | Saját címkék listázása, létrehozása és átnevezése, hozzárendelés és levétel. A név hossza 1–50 karakter. Egy tulajdonoson belül a címkenév kis- és nagybetűtől függetlenül egyedi. |
| `index.html`, `js/app.js`, `css/site.css` | Címkeszerkesztő, megbeszélésenkénti címkegombok és kereshető szűrő mindkét listanézetben. |

## A három elfogadási teszt

```powershell
dotnet test MeetingNotesAPI_NET10/MeetingNotesAPI.slnx
```

A három xUnit-teszt a Visual Studio Test Explorer ablakából külön is futtatható. Mindegyik saját ideiglenes SQLite-adatbázist használ, és közvetlenül a címkevezérlőt hívja.

| Próba | Lépések | Elvárt eredmény |
|---|---|---|
| Tartós mentés | Címke létrehozása, adatbázis-kapcsolat lezárása, majd a fájl újranyitása új adatbázis-kontextussal. | Ugyanaz az azonosító és név olvasható vissza. A felületen az API leállításával és újraindításával is bemutatható. |
| Kétszeri hozzárendelés | Ugyanaz a felhasználó ugyanahhoz a megbeszéléshez kétszer hozzárendeli ugyanazt a címkét. | Mindkét művelet 204-es eredményt ad, az adatbázisban egy kapcsolat marad. |
| Idegen címke módosítása | Egy második felhasználó megpróbálja átnevezni az első címkéjét. | A vezérlő 404-es eredményt ad, az eredeti név megmarad. |
