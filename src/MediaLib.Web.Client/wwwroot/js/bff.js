const JSON_HEADERS = { "Content-Type": "application/json" };

async function getCsrfToken() {
  const response = await fetch("/bff/csrf", {
    method: "GET",
    credentials: "same-origin",
    cache: "no-store",
    headers: { "Cache-Control": "no-cache" }
  });

  if (!response.ok) {
    return { ok: false, status: response.status, body: await response.text() };
  }

  const payload = await response.json();
  return { ok: true, status: response.status, body: payload };
}

async function sendMutation(path, method, body) {
  const csrf = await getCsrfToken();
  if (!csrf.ok || !csrf.body.requestToken) {
    return {
      ok: false,
      status: csrf.status || 400,
      body: JSON.stringify({
        title: "Protection anti-CSRF indisponible",
        detail: "Impossible de sécuriser la requête. Rechargez la page puis réessayez.",
        status: 400
      })
    };
  }

  const headers = {
    ...JSON_HEADERS,
    "RequestVerificationToken": csrf.body.requestToken
  };

  const response = await fetch(path, {
    method,
    credentials: "same-origin",
    cache: "no-store",
    headers,
    body: body === null ? undefined : body
  });

  return {
    ok: response.ok,
    status: response.status,
    body: await response.text()
  };
}

export async function connexion(body) {
  return await sendMutation("/bff/login", "POST", body);
}

export async function inscription(body) {
  return await sendMutation("/api/auth/inscription", "POST", body);
}

export async function deconnexion() {
  return await sendMutation("/bff/logout", "POST", null);
}
