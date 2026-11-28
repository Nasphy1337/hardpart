#!/usr/bin/env bash
set -euo pipefail

[ ! -d '/agent/repos/env-ready' ] || cd '/agent/repos/env-ready' || exit $?

export DEBIAN_FRONTEND=noninteractive
sudo apt-get update -qq
sudo apt-get install -y -qq dotnet-sdk-8.0 mono-complete fonts-comfortaa gtk2-engines-murrine curl ca-certificates

NUGET_EXE="${HOME}/.local/share/nuget/nuget.exe"
if [ ! -f "${NUGET_EXE}" ]; then
  mkdir -p "$(dirname "${NUGET_EXE}")"
  curl -fsSL -o "${NUGET_EXE}" https://dist.nuget.org/win-x86-commandline/v6.11.1/nuget.exe
fi

mono "${NUGET_EXE}" restore osu-trainer.sln -NonInteractive

REF_TARGETS="${HOME}/.nuget/packages/microsoft.netframework.referenceassemblies.net48/1.0.3/build/Microsoft.NETFramework.ReferenceAssemblies.net48.targets"
if [ ! -f "${REF_TARGETS}" ]; then
  mono "${NUGET_EXE}" install Microsoft.NETFramework.ReferenceAssemblies.net48 -Version 1.0.3 -NonInteractive -OutputDirectory "${HOME}/.nuget/nuget-install"
fi

chmod +x osu-trainer/binaries/oppai 2>/dev/null || true
dotnet build osu-trainer.sln -c Debug --nologo -v:m
