#!/bin/bash
set -e
cd "$(dirname "$0")"
./app/compilar.sh "$PWD/Diagnostico-ITTOKKIBOOST.exe"
sed 's#https://ittokkiboost.srnunes71.workers.dev#http://127.0.0.1:8799#' app/Programa.cs > /tmp/PT.cs
./app/compilar.sh "$PWD/teste/tela-teste.exe" /tmp/PT.cs
R=/usr/lib/mono/4.7.2-api
dotnet $(ls /usr/lib/dotnet/sdk/*/Roslyn/bincore/csc.dll) -nologo -target:exe -nostdlib+ -noconfig -langversion:latest -nowarn:0649,0169 -out:teste/leitura-teste.exe $(for a in mscorlib System System.Core System.Management System.Web.Extensions; do echo -r:$R/$a.dll; done) teste/Console.cs app/Leitura.cs app/Detalhes.cs
sha256sum Diagnostico-ITTOKKIBOOST.exe
dotnet $(ls /usr/lib/dotnet/sdk/*/Roslyn/bincore/csc.dll) -nologo -target:exe -nostdlib+ -noconfig -langversion:latest -nowarn:0649,0169 -out:/tmp/simulado.exe $(for a in mscorlib System System.Core System.Management System.Web.Extensions; do echo -r:$R/$a.dll; done) teste/Simulado.cs app/Leitura.cs app/Detalhes.cs
