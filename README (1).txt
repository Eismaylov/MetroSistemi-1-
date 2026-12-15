METRO İDARƏETMƏ SİSTEMİ (Windows Forms, C#, .NET 8)

İŞƏ SALMAQ:
1. Visual Studio 2022 -> File -> Open -> Project/Solution -> MetroSistemi.csproj
   (".NET desktop development" workload quraşdırılmalıdır)
2. F5 basın.

Komanda xəttindən:  dotnet run

İMKANLAR:
- Metro xəritəsi (kodla çəkilib: xətlər, stansiyalar, qatar şəkli, "M" loqosu)
- Sol klik = haradan, sağ klik = hara; ən qısa marşrut + xətt dəyişmə + vaxt
- Öz metro şəklinizi fon kimi yükləmək ("Fon şəkli yüklə")
- Bilet satışı (nağd / BakıKart), satış tarixçəsi və gəlir
- BakıKart yaratmaq, balans artırmaq
- Qatar cədvəli
- Məlumatlar %AppData%\MetroSistemi\data.json faylında saxlanır

Stansiya adları/koordinatları Models.cs -> MetroNetwork() konstruktorunda dəyişdirilə bilər.
