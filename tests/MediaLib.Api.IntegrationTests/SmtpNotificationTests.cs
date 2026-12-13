namespace MediaLib.Api.IntegrationTests;

using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Text;
using MediaLib.Application.Ports;
using MediaLib.Domain.Entities;
using MediaLib.Infrastructure.Data;
using MediaLib.Infrastructure.Services;
using MediaLib.Shared.Constants;
using MediaLib.Shared.Dto;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Shouldly;
using Xunit;

public sealed class SmtpNotificationTests
{
    [Fact]
    public async Task SmtpEmailSenderIgnoreEnvoiQuandDesactive()
    {
        var sender = new SmtpEmailSender(
            Options.Create(new SmtpOptions { Enabled = false, Host = "127.0.0.1", Port = 1 }),
            NullLogger<SmtpEmailSender>.Instance);

        await sender.EnvoyerAsync(
            new EmailMessage("membre@exemple.test", "Test", "Corps"),
            CancellationToken.None);
    }

    [Fact]
    public async Task SmtpEmailSenderTransmetLeMessageSurLeProtocoleSmtp()
    {
        await using var serveur = new ServeurSmtpFactice();
        serveur.Demarrer();

        var sender = new SmtpEmailSender(
            Options.Create(new SmtpOptions
            {
                Enabled = true,
                Host = "127.0.0.1",
                Port = serveur.Port,
                EnableSsl = false,
                FromAddress = "noreply@medialib.local",
                FromName = "MediaLib",
                TimeoutSecondes = 5,
            }),
            NullLogger<SmtpEmailSender>.Instance);

        await sender.EnvoyerAsync(
            new EmailMessage(
                "membre@exemple.test",
                "[MediaLib] Livre disponible",
                "Votre réservation est prête.",
                "<p>Votre réservation est prête.</p>"),
            CancellationToken.None);

        var session = await serveur.AttendreMessageAsync(TimeSpan.FromSeconds(5));
        session.ShouldContain("MAIL FROM:<noreply@medialib.local>");
        session.ShouldContain("RCPT TO:<membre@exemple.test>");
        session.ShouldContain("Livre disponible");
    }

    [Fact]
    public void NotificationEmailDispatcherEncodeLeHtmlEtFormateLeTexte()
    {
        var utilisateur = new Utilisateur(
            "membre-1",
            "camille@exemple.test",
            "Dupont",
            "Camille",
            DateTimeOffset.UtcNow);

        var email = NotificationEmailDispatcher.ConstruireEmail(
            utilisateur,
            new NotificationEmailDemande(
                "membre-1",
                TypeNotification.ReservationDisponible,
                "Livre <disponible>",
                "« Dune » est prêt & réservé.",
                "/reservations"));

        email.Destinataire.ShouldBe("camille@exemple.test");
        email.Sujet.ShouldBe("[MediaLib] Livre <disponible>");
        email.CorpsTexte.ShouldContain("Bonjour Camille Dupont,");
        email.CorpsTexte.ShouldContain("/reservations");
        email.CorpsHtml.ShouldNotBeNull();
        email.CorpsHtml.ShouldContain("Livre &lt;disponible&gt;");
        email.CorpsHtml.ShouldContain("&amp;");
        email.CorpsHtml.ShouldNotContain("<disponible>");
    }

    [Fact]
    public async Task EfUnitOfWorkEnfileLesNotificationsAjouteesApresSauvegarde()
    {
        using var connexion = new SqliteConnection("Data Source=:memory:");
        connexion.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connexion).Options;
        using var db = new AppDbContext(options);
        db.Database.EnsureCreated();

        db.Users.Add(new AppUser
        {
            Id = "membre-1",
            UserName = "membre-1",
            NormalizedUserName = "MEMBRE-1",
            Email = "membre@exemple.test",
            NormalizedEmail = "MEMBRE@EXEMPLE.TEST",
            Nom = "Martin",
            Prenom = "Luc",
            Actif = true,
        });
        db.SaveChanges();

        var canal = new NotificationEmailCanal();
        using var uow = new EfUnitOfWork(db, canal);

        await uow.Notifications.AjouterAsync(
            Notification.Creer(
                "membre-1",
                TypeNotification.Amende,
                "Amende de retard",
                "Une amende de 2,00 € a été enregistrée.",
                "/emprunts/mes-emprunts",
                DateTimeOffset.UtcNow),
            CancellationToken.None);
        await uow.EnregistrerAsync(CancellationToken.None);

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(2));
        NotificationEmailDemande? recu = null;
        await foreach (var item in canal.LireToutAsync(cts.Token))
        {
            recu = item;
            break;
        }

        recu.ShouldNotBeNull();
        recu.UtilisateurId.ShouldBe("membre-1");
        recu.Type.ShouldBe(TypeNotification.Amende);
        recu.Titre.ShouldBe("Amende de retard");
    }

    [Fact]
    public async Task ModerationAvisDeclencheEnvoiSmtpVersLeMembre()
    {
        await using var serveur = new ServeurSmtpFactice();
        serveur.Demarrer();

        using var factory = new SmtpApiFactory(serveur.Port);
        using var client = factory.CreateClient();

        var jetonMembre = await InscrireEtConnecterAsync(client, "lecteur-smtp@exemple.test");
        var jetonAdmin = await CreerAdminEtConnecterAsync(factory, client, "admin-smtp@exemple.test");

        int livreId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            livreId = await db.Livres.Where(l => l.NombreDisponibles > 0).Select(l => l.Id).FirstAsync();
        }

        using var creationEmprunt = new HttpRequestMessage(HttpMethod.Post, "/api/emprunts")
        {
            Content = JsonContent.Create(new EmpruntCreer { LivreId = livreId }),
        };
        creationEmprunt.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jetonMembre);
        using var reponseEmprunt = await client.SendAsync(creationEmprunt, CancellationToken.None);
        reponseEmprunt.StatusCode.ShouldBe(HttpStatusCode.Created);

        using var creationAvis = new HttpRequestMessage(HttpMethod.Post, $"/api/livres/{livreId}/avis")
        {
            Content = JsonContent.Create(new { note = 5, commentaire = "Excellent ouvrage pour tester SMTP." }),
        };
        creationAvis.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jetonMembre);
        using var reponseAvis = await client.SendAsync(creationAvis, CancellationToken.None);
        reponseAvis.StatusCode.ShouldBe(HttpStatusCode.Created);
        var avisCree = await reponseAvis.Content.ReadFromJsonAsync<AvisDto>(CancellationToken.None);
        avisCree.ShouldNotBeNull();

        using var approbation = new HttpRequestMessage(HttpMethod.Post, $"/api/avis/{avisCree.Id}/approuver");
        approbation.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jetonAdmin);
        using var reponseApprobation = await client.SendAsync(approbation, CancellationToken.None);
        reponseApprobation.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var session = await serveur.AttendreMessageAsync(TimeSpan.FromSeconds(10));
        session.ShouldContain("MAIL FROM:<noreply@medialib.local>");
        session.ShouldContain("RCPT TO:<lecteur-smtp@exemple.test>");
        session.ShouldContain("Subject:");
    }

    private static async Task<string> InscrireEtConnecterAsync(HttpClient client, string email)
    {
        using var inscription = await client.PostAsJsonAsync(
            "/api/auth/inscription",
            new { email, motDePasse = "SmtpTest1A", nom = "Lecteur", prenom = "Smtp" },
            CancellationToken.None);
        inscription.StatusCode.ShouldBe(HttpStatusCode.Created);

        using var connexion = await client.PostAsJsonAsync(
            "/api/auth/connexion",
            new { email, motDePasse = "SmtpTest1A" },
            CancellationToken.None);
        connexion.StatusCode.ShouldBe(HttpStatusCode.OK);
        var jetons = await connexion.Content.ReadFromJsonAsync<TokenResponse>(CancellationToken.None);
        return jetons!.AccessToken;
    }

    private static async Task<string> CreerAdminEtConnecterAsync(
        WebApplicationFactory<Program> factory,
        HttpClient client,
        string email)
    {
        await InscrireEtConnecterAsync(client, email);
        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var user = await users.FindByEmailAsync(email);
        user.ShouldNotBeNull();
        (await users.AddToRoleAsync(user, Roles.Admin)).Succeeded.ShouldBeTrue();

        using var connexion = await client.PostAsJsonAsync(
            "/api/auth/connexion",
            new { email, motDePasse = "SmtpTest1A" },
            CancellationToken.None);
        connexion.StatusCode.ShouldBe(HttpStatusCode.OK);
        var jetons = await connexion.Content.ReadFromJsonAsync<TokenResponse>(CancellationToken.None);
        return jetons!.AccessToken;
    }

    private sealed class SmtpApiFactory(int portSmtp) : WebApplicationFactory<Program>
    {
        private readonly string _databasePath = Path.Combine(
            Path.GetTempPath(),
            $"medialib-smtp-tests-{Guid.NewGuid():N}.db");

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            ArgumentNullException.ThrowIfNull(builder);

            builder.UseEnvironment("Development");
            builder.UseSetting("Database:Provider", "Sqlite");
            builder.UseSetting("ConnectionStrings:MediaLibDb", $"Data Source={_databasePath}");
            builder.UseSetting("Jwt:Key", "sqlite-integration-test-key-with-at-least-32-bytes");
            builder.UseSetting("Seed:Comptes:Enabled", "false");
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["Smtp:Enabled"] = "true",
                    ["Smtp:Host"] = "127.0.0.1",
                    ["Smtp:Port"] = portSmtp.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    ["Smtp:EnableSsl"] = "false",
                    ["Smtp:FromAddress"] = "noreply@medialib.local",
                    ["Smtp:FromName"] = "MediaLib",
                    ["Assistant:GeminiApiKey"] = "",
                    ["Assistant:NvidiaApiKey"] = "",
                }));
            builder.ConfigureLogging(logging => logging
                .AddSimpleConsole(options => options.SingleLine = true)
                .SetMinimumLevel(LogLevel.Error));
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (!disposing)
            {
                return;
            }

            SqliteConnection.ClearAllPools();
            if (File.Exists(_databasePath))
            {
                File.Delete(_databasePath);
            }
        }
    }

    private sealed class ServeurSmtpFactice : IAsyncDisposable
    {
        private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
        private readonly TaskCompletionSource<string> _session = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly CancellationTokenSource _cts = new();
        private Task? _boucle;

        public int Port { get; private set; }

        public void Demarrer()
        {
            _listener.Start();
            Port = ((IPEndPoint)_listener.LocalEndpoint).Port;
            _boucle = Task.Run(() => AccepterAsync(_cts.Token));
        }

        public async Task<string> AttendreMessageAsync(TimeSpan timeout)
        {
            using var delai = new CancellationTokenSource(timeout);
            return await _session.Task.WaitAsync(delai.Token);
        }

        private async Task AccepterAsync(CancellationToken ct)
        {
            try
            {
                using var client = await _listener.AcceptTcpClientAsync(ct);
                using var stream = client.GetStream();
                using var reader = new StreamReader(stream, Encoding.ASCII);
                using var writer = new StreamWriter(stream, Encoding.ASCII) { NewLine = "\r\n", AutoFlush = true };

                await writer.WriteLineAsync("220 medialib.test ESMTP");
                var journal = new StringBuilder();
                var enData = false;

                while (!ct.IsCancellationRequested)
                {
                    var ligne = await reader.ReadLineAsync(ct);
                    if (ligne is null)
                    {
                        break;
                    }

                    journal.AppendLine(ligne);
                    if (enData)
                    {
                        if (ligne == ".")
                        {
                            enData = false;
                            await writer.WriteLineAsync("250 OK");
                        }

                        continue;
                    }

                    if (ligne.StartsWith("EHLO", StringComparison.OrdinalIgnoreCase)
                        || ligne.StartsWith("HELO", StringComparison.OrdinalIgnoreCase))
                    {
                        await writer.WriteLineAsync("250-medialib.test");
                        await writer.WriteLineAsync("250 OK");
                    }
                    else if (ligne.StartsWith("DATA", StringComparison.OrdinalIgnoreCase))
                    {
                        enData = true;
                        await writer.WriteLineAsync("354 End data with <CR><LF>.<CR><LF>");
                    }
                    else if (ligne.StartsWith("QUIT", StringComparison.OrdinalIgnoreCase))
                    {
                        await writer.WriteLineAsync("221 Bye");
                        _session.TrySetResult(journal.ToString());
                        break;
                    }
                    else
                    {
                        await writer.WriteLineAsync("250 OK");
                    }
                }
            }
            catch (Exception exception) when (exception is OperationCanceledException or ObjectDisposedException)
            {
                // Arrêt normal.
            }
            catch (Exception exception)
            {
                _session.TrySetException(exception);
            }
        }

        public async ValueTask DisposeAsync()
        {
            await _cts.CancelAsync();
            _listener.Stop();
            if (_boucle is not null)
            {
                await _boucle;
            }

            _cts.Dispose();
        }
    }
}
