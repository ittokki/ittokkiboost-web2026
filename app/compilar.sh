#!/bin/bash
set -e
cd "$(dirname "$0")"; R=/usr/lib/mono/4.7.2-api
dotnet $(ls /usr/lib/dotnet/sdk/*/Roslyn/bincore/csc.dll) -nologo -target:winexe -platform:anycpu -optimize+ -debug- -deterministic+ -nostdlib+ -noconfig -langversion:latest -nowarn:0649,0169,1701,1702 \
 -out:${1:-Diagnostico-ITTOKKIBOOST.exe} -win32icon:icone.ico -win32manifest:app.manifest -resource:logo.png,logo.png -resource:icone.ico,icone.ico \
 $(for a in mscorlib System System.Core System.Drawing System.Windows.Forms System.Management System.Web.Extensions; do echo -r:$R/$a.dll; done) ${2:-Programa.cs} Leitura.cs Detalhes.cs
