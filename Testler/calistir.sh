#!/bin/bash
# Sürüm 1.0 kural testleri (Git Bash). Asıl veritabanına dokunmaz: SigortaDB'nin yedeğinden SigortaDB_TestA..E kopyalarını kurar.
# Kullanım: bash Testler/calistir.sh <derlenmiş uygulama klasörü> <SigortaDB yedeği .bak>
UYG="$1"; BAK="$2"; S='np:\\.\pipe\MSSQL$SQLEXPRESS\sql\query'
KOK="$(cd "$(dirname "$0")/.." && pwd)"; CSC=/c/Windows/Microsoft.NET/Framework64/v4.0.30319/csc.exe
[ -f "$UYG/SigortaPoliceYonetimi.exe" ] && [ -n "$BAK" ] || { echo "Kullanım: calistir.sh <uygulama klasörü> <yedek.bak>"; exit 2; }
CAL="$(mktemp -d)"; ANAHTAR="$(cygpath -m "$CAL")/test.anahtar";   # asıl anahtara dokunulmaz
 cp "$UYG"/*.dll "$UYG"/*.exe "$CAL/"
VERI="$(sqlcmd -S "$S" -E -C -W -h -1 -Q "SET NOCOUNT ON; SELECT CONVERT(nvarchar(300), SERVERPROPERTY('InstanceDefaultDataPath'))" | head -1 | tr -d '\r')"
kopya() {
  sqlcmd -S "$S" -E -C -b -Q "IF DB_ID('SigortaDB_Test$1') IS NOT NULL EXEC('ALTER DATABASE SigortaDB_Test$1 SET SINGLE_USER WITH ROLLBACK IMMEDIATE'); RESTORE DATABASE SigortaDB_Test$1 FROM DISK=N'$BAK' WITH REPLACE, MOVE 'SigortaDB' TO N'${VERI}SigortaDB_Test$1.mdf', MOVE 'SigortaDB_log' TO N'${VERI}SigortaDB_Test$1_log.ldf'; EXEC('ALTER DATABASE SigortaDB_Test$1 SET MULTI_USER');" > /dev/null &&
  sqlcmd -S "$S" -E -C -b -d "SigortaDB_Test$1" -i "$(cygpath -w "$KOK/Veritabani/Guncelleme_03.sql")" > /dev/null
}
test() {   # $1: test adı, $2: veritabanı harfi
  cp "$KOK/Testler/$1.cs" "$CAL/"
  (cd "$CAL" && "$CSC" -nologo -out:$1.exe -r:SigortaPoliceYonetimi.exe -r:System.Data.dll -r:System.Windows.Forms.dll -r:System.Drawing.dll -r:System.Configuration.dll $1.cs | grep error)
  sed -e "s/Initial Catalog=[A-Za-z_]*;/Initial Catalog=SigortaDB_Test$2;/" -e "s|<appSettings[^>]*>|<appSettings><add key=\"TcAnahtarYolu\" value=\"$ANAHTAR\" /></appSettings>|" "$UYG/SigortaPoliceYonetimi.exe.config" > "$CAL/$1.exe.config"
  kopya $2 && echo "$1: $(cd "$CAL" && timeout 90 ./$1.exe | grep -E 'KALDI  |^KALDI|geçti|GEÇTİ,|ÖZET' | tail -4 | tr '\n' ' ')"
}
(test test_kurallar A; test test_kimlik A) & (test test_hesap B; test test_tc B) & test test_odeme C & test test_bildirim D & test test_musteri E & wait
