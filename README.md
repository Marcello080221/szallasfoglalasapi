# Szállásfoglalási rendszer

A projekt egy kisebb panzió szállásfoglalási rendszerének API-ja.
A rendszer segítségével kezelhetők a szobák, a vendégek,
a foglalások és az értékelések.

## Felhasznált technológiák

- C#
- ASP.NET Core Web API
- .NET 10
- Entity Framework Core
- SQLite
- Swagger
- Git és GitHub

## A projekt futtatása

A projekt futtatásához .NET 10 SDK szükséges.

    dotnet restore SzallasfoglalasAPI.csproj
    dotnet build SzallasfoglalasAPI.csproj
    dotnet run --project SzallasfoglalasAPI.csproj

Fejlesztői módban az adatbázis és a kezdeti adatok
automatikusan létrejönnek.

A Swagger felület a szerver /swagger útvonalán érhető el.

## Adatbázis

Az adatbázis öt táblából áll:

- RoomTypes – Szobatípusok
- Rooms – Szobák
- Guests – Vendégek
- Bookings – Foglalások
- Reviews – Értékelések

Az adatbázis SQLite alapú, a táblák Entity Framework Core
migrációkkal jönnek létre.

A kapcsolódó rekordok törlését idegenkulcs-megszorítások
korlátozzák az adatok épségének megőrzése érdekében.

## API-végpontok

| Végpont | Funkció |
| --- | --- |
| /api/roomtypes | Szobatípusok kezelése |
| /api/rooms | Szobák kezelése |
| /api/guests | Vendégek kezelése |
| /api/bookings | Foglalások kezelése |
| /api/reviews | Értékelések kezelése |
| /api/rooms/available | Szabad szobák keresése |
| /api/reports/occupancy | Szobák kihasználtsága |
| /api/reports/revenue | Bevételi kimutatás |
| /api/reports/ratings | Átlagos értékelések |
| /api/reports/top-guests | Legtöbbet foglaló vendégek |

## Üzleti szabályok

- Csak aktív szoba foglalható.
- Az érvényes foglalások nem fedhetik egymást ugyanazon szobánál.
- A vendégek száma nem lépheti túl a szoba kapacitását.
- A foglalás ára automatikusan számítódik.
- A kijelentkezés dátuma későbbi kell legyen a bejelentkezésnél.
- Értékelés csak lezárt foglaláshoz adható.
- Egy foglaláshoz legfeljebb egy értékelés tartozhat.
- Az értékelés 1 és 5 közötti érték lehet.
- A foglalás állapota meghatározott sorrendben változhat.
- Lemondás csak az érkezés előtt lehetséges.

## Kimutatások

A rendszer négy különböző kimutatást biztosít:

- Szobatípusonkénti kihasználtság.
- Adott időszak bevétele.
- Szobánkénti átlagos értékelés.
- Legtöbbet foglaló vendégek.

A foglaltság az aktív szobák alapján számítódik.
A bevétel a lezárt foglalások kijelentkezési dátuma
alapján számítódik, a záró dátum nélkül.

A lemondott foglalások nem számítanak bele a
legtöbbet foglaló vendégek kimutatásába.

Értékelés hiányában az átlag értéke null.

## Hibakezelés

A rendszer központi hibakezelést és naplózást használ.
Váratlan szerverhiba esetén az API egységes hibaüzenetet
küld vissza, a hiba részleteit pedig naplózza.

## Tesztelés

Az API a Swagger felületén és a Tests mappában
található HTTP-fájlokkal tesztelhető.

Az automatizált tesztek futtatása:

    dotnet test SzallasfoglalasAPI.Tests/SzallasfoglalasAPI.Tests.csproj

## Feladatmegosztás

### Első csapattag

- Adatbázis kialakítása
- Migrációk
- Szobatípusok kezelése
- Szobák kezelése
- Vendégek kezelése
- Szabad szobák keresése
- Kimutatások
- Központi hibakezelés

### Második csapattag

- Foglalások kezelése
- Foglalási üzleti szabályok
- Értékelések kezelése
- Automatizált tesztek

## Felhasznált források

- https://learn.microsoft.com/aspnet/core/
- https://learn.microsoft.com/ef/core/
- https://www.sqlite.org/docs.html
- ChatGPT – fejlesztési segítség és kódminták

## Adatbázisdiagram

![Adatbázisdiagram](docs/Panzio_adatmodell.webp)


## Egyéni önértékelés

<details>
<summary>Tóth Sándor Benedek – Önértékelés</summary>

Elégedett vagyok az elkészült projekttel és a saját munkámmal is. A fejlesztés során az adatbázis felépítésével és az összetettebb lekérdezésekkel foglalkoztam a legtöbbet. A migrációknál és a GitHub használatánál adódtak nehézségek, de ezeket sikerült megoldani, és közben sokat tanultam.

A közös munka jól működött, a feladatokat arányosan osztottuk el, és mindketten haladtunk a saját részünkkel. Szerintem sikerült egy átlátható, jól felépített rendszert létrehoznunk.

Amin változtatnék, az elsősorban a fejlesztés ütemezése és a tesztelés. Ha már az elején pontosabban megterveztük volna a munkafolyamatot, hatékonyabban tudtunk volna haladni.

</details>

