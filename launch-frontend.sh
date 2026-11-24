#!/usr/bin/env bash
# ==============================================================================
# launch-frontend.sh — Lance le frontend MediaLib (Blazor Auto)
# Prérequis : SDK .NET 10 installé (voir global.json : 10.0.404)
# ==============================================================================
set -euo pipefail

PROJECT="src/MediaLib.Web/MediaLib.Web.csproj"
REQUIRED_SDK="10.0.404"

echo "🔍 Vérification du SDK .NET..."

if ! dotnet --list-sdks | grep -q "$REQUIRED_SDK"; then
    echo "❌ SDK .NET $REQUIRED_SDK introuvable."
    echo "   Installez-le depuis : https://dotnet.microsoft.com/download/dotnet/10.0"
    echo "   Ou : brew install --cask dotnet-sdk"
    exit 1
fi

echo "✅ SDK .NET $REQUIRED_SDK détecté."

echo "📦 Restauration des packages..."
dotnet restore "$PROJECT"

echo "🔨 Build strict (-warnaserror)..."
dotnet build "$PROJECT" -warnaserror

echo "🚀 Lancement du frontend..."
dotnet run --project "$PROJECT"
