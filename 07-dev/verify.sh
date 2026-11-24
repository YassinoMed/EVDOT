#!/usr/bin/env bash
# Vérification unique : build strict, tests, format, vulnérabilités.
set -euo pipefail
echo "▶ restore";  dotnet restore
echo "▶ build";    dotnet build --no-restore -warnaserror -c Release
echo "▶ format";   dotnet format --verify-no-changes --no-restore
echo "▶ tests";    dotnet test --no-build -c Release --logger "trx;LogFileName=results.trx" --results-directory ./TestResults
echo "▶ vuln";     out=$(dotnet list package --vulnerable --include-transitive 2>&1); echo "$out"
if echo "$out" | grep -q "has the following vulnerable packages"; then echo "✖ dépendances vulnérables"; exit 1; fi
echo "✔ VERIFY OK"
