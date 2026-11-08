# Platform és fejlesztői környezet

---
## PLATFORM
> **Operációs rendszer**
>> Windows 11
>
> **Nyelv és keretrendszer**
>> C#, Avalonia UI 12 (grafikus felület)

---
## FEJLESZTŐI KÖRNYEZET
> **JetBrains Rider**
>
> **Visual Studio Code**

A csapat mindhárom tagja Windows operációs rendszert használt, a programot minden esetben Windows 11 alatt fordítottuk.

---
## EGYÉB ESZKÖZÖK
> **GitHub**
>> A változtatások követésére és a közös munkára.
>
> **Blender**
>> A programban használt ikonok elkészítésére.

---
## FORDÍTÁS

---
- A projektet Rideren vagy Visual Studio Code-on belül fordítottuk (Release konfiguráció).
- A futtatható állomány (`robot.exe`) a projekt mappájából a következő paranccsal is előállítható:

```
dotnet publish -c Release -r win-x64
```

- A kész, lefordított alkalmazás a beadott mappában található, és megfelel a forráskódnak.

---
## FUTTATÁS

---
```
robot.exe input_001.txt output_001.txt
robot.exe -q input_001.txt output_001.txt
```