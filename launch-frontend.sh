#!/usr/bin/env bash
# ==============================================================================
# launch-frontend.sh — Lance le frontend MediaLib (Blazor Auto)
# Prérequis : SDK .NET 10 (voir global.json : 10.0.404)
#
# Le serveur DOIT écouter en HTTPS : l'anti-CSRF est configuré avec
# AntiforgeryOptions.Cookie.SecurePolicy = Always. En HTTP, les pages contenant
# un formulaire échouent avec « the current request is not an SSL request ».
# ==============================================================================
set -euo pipefail

PROJECT="src/MediaLib.Web/MediaLib.Web.csproj"
API_PROJECT="src/MediaLib.Api/MediaLib.Api.csproj"
REQUIRED_SDK="10.0.404"
WEB_URL="${WEB_URL:-https://localhost:5099}"
API_URL="${API_URL:-http://localhost:5098}"

# Le SDK 10 peut être installé hors du PATH système (ex. ~/.dotnet).
if [ -x "$HOME/.dotnet/dotnet" ]; then
    export DOTNET_ROOT="$HOME/.dotnet"
    export PATH="$HOME/.dotnet:$PATH"
fi

export ASPNETCORE_ENVIRONMENT="${ASPNETCORE_ENVIRONMENT:-Development}"

echo "🔍 Vérification du SDK .NET..."

if ! dotnet --list-sdks | grep -q "$REQUIRED_SDK"; then
    echo "❌ SDK .NET $REQUIRED_SDK introuvable."
    echo "   Installez-le depuis : https://dotnet.microsoft.com/download/dotnet/10.0"
    echo "   Ou : brew install --cask dotnet-sdk"
    exit 1
fi

echo "✅ SDK .NET $REQUIRED_SDK détecté ($(command -v dotnet))."

echo "📦 Restauration des packages..."
dotnet restore MediaLib.slnx

echo "🔨 Build strict (-warnaserror)..."
dotnet build MediaLib.slnx --no-restore -warnaserror

echo "🔧 Démarrage de l'API sur $API_URL"
dotnet run --project "$API_PROJECT" --no-build --urls "$API_URL" &
API_PID=$!
trap 'kill "$API_PID" 2>/dev/null || true' EXIT

echo "🚀 Démarrage du frontend sur $WEB_URL"
echo "   Ouvrez : $WEB_URL"
dotnet run --project "$PROJECT" --no-build --urls "$WEB_URL"
