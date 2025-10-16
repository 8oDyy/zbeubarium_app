using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using zbeubarium_app.Models;

namespace zbeubarium_app.Services;

public class AuthService
{
    private readonly HttpClient _httpClient;

    // === IMPORTANT ===
    // Base URL de ton API Azure (pas localhost)
    private const string API_BASE_URL = "http://20.199.83.120";

    // Token ADMIN (cache mémoire, utilisé SEULEMENT pour /getalllogin)
    private string? _cachedAdminToken;
    private DateTime _tokenExpiration;

    public AuthService()
    {
        _httpClient = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(30)
        };

        // Pré-initialisation (optionnelle) du token admin
        _ = InitializeAdminTokenAsync();
    }

    private async Task InitializeAdminTokenAsync()
    {
        try
        {
            System.Diagnostics.Debug.WriteLine("[INIT] Initialisation du token admin au démarrage");
            await GetAdminTokenAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[INIT] Erreur lors de l'initialisation: {ex.Message}");
        }
    }

    // ============================
    // LOGIN UTILISATEUR (JWT)
    // ============================
    public async Task<LoginResponse> LoginAsync(string username, string password)
    {
        try
        {
            username = (username ?? "alex").Trim();
            password = (password ?? "caca1234");

            System.Diagnostics.Debug.WriteLine($"[Auth] Tentative login pour '{username}'");

            // On va forcer un Accept: application/json (certaines API le checkent)
            _httpClient.DefaultRequestHeaders.Remove("Accept");
            _httpClient.DefaultRequestHeaders.Add("Accept", "application/json");

            // == 1) Tentatives directes (username/login) sur /login en FORM puis JSON ==
            foreach (var field in new[] { "username", "login" })
            {
                // FORM
                var rForm = await TryLoginFormAsync(API_BASE_URL, field, username, password);
                if (rForm.ok)
                {
                    Preferences.Set("user_jwt", rForm.token!);
                    System.Diagnostics.Debug.WriteLine($"[Auth] ✅ FORM OK ({field}) — JWT={rForm.token!.Split('.').Length} segments");
                    return await CompleteLoginWithUserInfoAsync(username, rForm.token!);
                }

                // JSON
                var rJson = await TryLoginJsonAsync(API_BASE_URL, field, username, password);
                if (rJson.ok)
                {
                    Preferences.Set("user_jwt", rJson.token!);
                    System.Diagnostics.Debug.WriteLine($"[Auth] ✅ JSON OK ({field}) — JWT={rJson.token!.Split('.').Length} segments");
                    return await CompleteLoginWithUserInfoAsync(username, rJson.token!);
                }
            }

            // == 2) Fallback: retrouver l'email exact via /getalllogin (token admin) puis retenter avec email ==
            var adminToken = await GetAdminTokenAsync();
            if (!string.IsNullOrEmpty(adminToken))
            {
                var req = new HttpRequestMessage(HttpMethod.Get, $"{API_BASE_URL}/getalllogin");
                req.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", adminToken);
                var usersResp = await _httpClient.SendAsync(req);
                var usersTxt = await usersResp.Content.ReadAsStringAsync();

                System.Diagnostics.Debug.WriteLine($"[Auth] GET /getalllogin → {(int)usersResp.StatusCode} {usersResp.ReasonPhrase}");
                System.Diagnostics.Debug.WriteLine($"[Auth] users body: {usersTxt}");

                if (usersResp.IsSuccessStatusCode)
                {
                    var users = JsonSerializer.Deserialize<List<ApiUser>>(usersTxt, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new();
                    var u = users.FirstOrDefault(x => x.Username.Equals(username, StringComparison.OrdinalIgnoreCase))
                            ?? (username.Contains("@") ? users.FirstOrDefault(x => x.Email.Equals(username, StringComparison.OrdinalIgnoreCase)) : null);

                    if (u != null)
                    {
                        var email = (u.Email ?? "").Trim();
                        System.Diagnostics.Debug.WriteLine($"[Auth] Retry avec email récupéré: '{email}' — pwd match local: {string.Equals(password, u.Password)}");

                        // 2.a FORM avec email
                        var rFormEmail = await TryLoginFormAsync(API_BASE_URL, "email", email, password);
                        if (rFormEmail.ok)
                        {
                            Preferences.Set("user_jwt", rFormEmail.token!);
                            System.Diagnostics.Debug.WriteLine($"[Auth] ✅ FORM OK (email) — JWT={rFormEmail.token!.Split('.').Length} segments");
                            return await CompleteLoginWithUserInfoAsync(u.Username, rFormEmail.token!);
                        }

                        // 2.b JSON avec email
                        var rJsonEmail = await TryLoginJsonAsync(API_BASE_URL, "email", email, password);
                        if (rJsonEmail.ok)
                        {
                            Preferences.Set("user_jwt", rJsonEmail.token!);
                            System.Diagnostics.Debug.WriteLine($"[Auth] ✅ JSON OK (email) — JWT={rJsonEmail.token!.Split('.').Length} segments");
                            return await CompleteLoginWithUserInfoAsync(u.Username, rJsonEmail.token!);
                        }

                        // 2.c DERNIER ESSAI: GET querystring (email+password)
                        var url = $"{API_BASE_URL}/login?email={Uri.EscapeDataString(email)}&password={Uri.EscapeDataString(password)}";
                        System.Diagnostics.Debug.WriteLine($"[Auth] GET {url}");
                        var respGet = await _httpClient.GetAsync(url);
                        var txtGet = await respGet.Content.ReadAsStringAsync();
                        System.Diagnostics.Debug.WriteLine($"[Auth] /login(GET) → {(int)respGet.StatusCode} {respGet.ReasonPhrase}");
                        System.Diagnostics.Debug.WriteLine($"[Auth] body(GET): {txtGet}");

                        if (respGet.IsSuccessStatusCode)
                        {
                            try
                            {
                                var obj = JsonSerializer.Deserialize<ApiLoginResponse>(txtGet, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                                if (obj != null && !string.IsNullOrEmpty(obj.Token))
                                {
                                    Preferences.Set("user_jwt", obj.Token);
                                    System.Diagnostics.Debug.WriteLine($"[Auth] ✅ GET OK (email) — JWT={obj.Token.Split('.').Length} segments");
                                    return await CompleteLoginWithUserInfoAsync(u.Username, obj.Token);
                                }
                            }
                            catch { /* ignore */ }
                        }
                    }
                }
            }
            else
            {
                System.Diagnostics.Debug.WriteLine("[Auth] ⚠️ Token admin indisponible pour fallback email");
            }

            System.Diagnostics.Debug.WriteLine("[Auth] ❌ Toutes les tentatives /login ont échoué");
            return new LoginResponse { Success = false, Message = "Identifiants incorrects" };
        }
        catch (Exception ex)
        {
            return new LoginResponse { Success = false, Message = $"Erreur: {ex.Message}" };
        }
    }



    private async Task<(bool ok, string? token)> TryLoginFormAsync(string baseUrl, string userField, string user, string pass)
    {
        var url = $"{baseUrl}/login";
        var form = new FormUrlEncodedContent(new[]
        {
        new KeyValuePair<string,string>(userField, user),
        new KeyValuePair<string,string>("password", pass),
    });

        System.Diagnostics.Debug.WriteLine($"[Auth] POST FORM {url} ({userField})");
        var resp = await _httpClient.PostAsync(url, form);
        var txt = await resp.Content.ReadAsStringAsync();
        System.Diagnostics.Debug.WriteLine($"[Auth] → {(int)resp.StatusCode} {resp.ReasonPhrase}");
        System.Diagnostics.Debug.WriteLine($"[Auth] body: {txt}");

        if (!resp.IsSuccessStatusCode) return (false, null);

        try
        {
            var obj = JsonSerializer.Deserialize<ApiLoginResponse>(txt, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            return (!string.IsNullOrEmpty(obj?.Token), obj?.Token);
        }
        catch { return (false, null); }
    }

    private async Task<(bool ok, string? token)> TryLoginJsonAsync(string baseUrl, string userField, string user, string pass)
    {
        var url = $"{baseUrl}/login";
        var body = new Dictionary<string, string> { [userField] = user, ["password"] = pass };
        var json = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");

        System.Diagnostics.Debug.WriteLine($"[Auth] POST JSON {url} ({userField})");
        System.Diagnostics.Debug.WriteLine($"[Auth] JSON Body: {JsonSerializer.Serialize(body)}");

        var resp = await _httpClient.PostAsync(url, json);
        var txt = await resp.Content.ReadAsStringAsync();
        System.Diagnostics.Debug.WriteLine($"[Auth] → {(int)resp.StatusCode} {resp.ReasonPhrase}");
        System.Diagnostics.Debug.WriteLine($"[Auth] body: {txt}");

        if (!resp.IsSuccessStatusCode) return (false, null);

        try
        {
            var obj = JsonSerializer.Deserialize<ApiLoginResponse>(txt, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            return (!string.IsNullOrEmpty(obj?.Token), obj?.Token);
        }
        catch { return (false, null); }
    }

    private async Task DebugListUsersAsync()
    {
        try
        {
            var adminToken = await GetAdminTokenAsync();
            if (string.IsNullOrEmpty(adminToken))
            {
                System.Diagnostics.Debug.WriteLine("[Auth] ⚠️ Pas de token admin pour /getalllogin");
                return;
            }

            var req = new HttpRequestMessage(HttpMethod.Get, $"{API_BASE_URL}/getalllogin");
            req.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", adminToken);
            var resp = await _httpClient.SendAsync(req);
            var txt = await resp.Content.ReadAsStringAsync();

            System.Diagnostics.Debug.WriteLine($"[Auth] GET /getalllogin → {(int)resp.StatusCode} {resp.ReasonPhrase}");
            System.Diagnostics.Debug.WriteLine($"[Auth] users body: {txt}");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Auth] DebugListUsers EX: {ex.Message}");
        }
    }


    private async Task<(bool ok, string? token)> TryLoginFormAsync(string baseUrl, string username, string password)
    {
        var url = $"{baseUrl}/login";
        var form = new FormUrlEncodedContent(new[]
        {
        new KeyValuePair<string,string>("username", username),
        new KeyValuePair<string,string>("password", password),
    });

        System.Diagnostics.Debug.WriteLine($"[Auth] POST FORM {url}");
        var resp = await _httpClient.PostAsync(url, form);
        var txt = await resp.Content.ReadAsStringAsync();
        System.Diagnostics.Debug.WriteLine($"[Auth] /login(FORM) → {(int)resp.StatusCode} {resp.ReasonPhrase}");
        System.Diagnostics.Debug.WriteLine($"[Auth] body(FORM): {txt}");

        if (!resp.IsSuccessStatusCode) return (false, null);

        try
        {
            var obj = JsonSerializer.Deserialize<ApiLoginResponse>(txt, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            return (!string.IsNullOrEmpty(obj?.Token), obj?.Token);
        }
        catch { return (false, null); }
    }

    private async Task<(bool ok, string? token)> TryLoginJsonAsync(string baseUrl, string username, string password)
    {
        var url = $"{baseUrl}/login";
        var body = new { username, password };
        var json = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");

        System.Diagnostics.Debug.WriteLine($"[Auth] POST JSON {url}");
        System.Diagnostics.Debug.WriteLine($"[Auth] JSON Body: {JsonSerializer.Serialize(body)}");

        var resp = await _httpClient.PostAsync(url, json);
        var txt = await resp.Content.ReadAsStringAsync();
        System.Diagnostics.Debug.WriteLine($"[Auth] /login(JSON) → {(int)resp.StatusCode} {resp.ReasonPhrase}");
        System.Diagnostics.Debug.WriteLine($"[Auth] body(JSON): {txt}");

        if (!resp.IsSuccessStatusCode) return (false, null);

        try
        {
            var obj = JsonSerializer.Deserialize<ApiLoginResponse>(txt, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            return (!string.IsNullOrEmpty(obj?.Token), obj?.Token);
        }
        catch { return (false, null); }
    }


    /// <summary>
    /// Complète le login : enregistre les infos utilisateur via /getalllogin (token admin),
    /// conserve le JWT utilisateur et retourne la réponse finale.
    /// </summary>
    private async Task<LoginResponse> CompleteLoginWithUserInfoAsync(string usernameOrEmail, string userJwt)
    {
        try
        {
            // On tente de récupérer les infos via /getalllogin (token admin)
            var adminToken = await GetAdminTokenAsync();
            if (!string.IsNullOrEmpty(adminToken))
            {
                var reqUsers = new HttpRequestMessage(HttpMethod.Get, $"{API_BASE_URL}/getalllogin");
                reqUsers.Headers.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", adminToken);

                var usersResp = await _httpClient.SendAsync(reqUsers);
                var usersTxt = await usersResp.Content.ReadAsStringAsync();
                System.Diagnostics.Debug.WriteLine($"[Auth] GET /getalllogin → {(int)usersResp.StatusCode} {usersResp.ReasonPhrase}");

                if (usersResp.IsSuccessStatusCode)
                {
                    var users = JsonSerializer.Deserialize<List<ApiUser>>(usersTxt,
                        new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new();

                    // match par username OU email
                    var u = users.FirstOrDefault(x =>
                                x.Username.Equals(usernameOrEmail, StringComparison.OrdinalIgnoreCase) ||
                                (!string.IsNullOrWhiteSpace(x.Email) &&
                                 x.Email.Equals(usernameOrEmail, StringComparison.OrdinalIgnoreCase)));

                    if (u != null)
                    {
                        // ✅ Utilisateur trouvé : on remplit les prefs + AppState
                        SafeSetPref("user_id", u.IdUser.ToString());
                        SafeSetPref("username", u.Username);
                        SafeSetPref("email", u.Email ?? string.Empty);
                        SafeSetPref("user_jwt", userJwt); // JWT utilisateur

                        AppState.CurrentUser = new User
                        {
                            IdUser = u.IdUser,
                            Username = u.Username,
                            Email = u.Email ?? string.Empty,
                            CreationDate = DateTime.TryParse(u.DateCreation, out var dt) ? dt : DateTime.Now
                        };

                        return new LoginResponse
                        {
                            Success = true,
                            Message = "Connexion réussie",
                            Token = userJwt,
                            User = AppState.CurrentUser
                        };
                    }
                }
            }

            // ❗ Cas particulier: /login a réussi (on a un JWT) mais /getalllogin n’a pas ce compte (ex: admin)
            // → on ne bloque pas : on crée un profil minimal à partir de ce qu’on sait.
            var fallbackUser = new User
            {
                IdUser = -1,                         // inconnu côté /getalllogin
                Username = usernameOrEmail,
                Email = usernameOrEmail.Contains("@") ? usernameOrEmail : string.Empty
            };

            SafeSetPref("user_id", fallbackUser.IdUser.ToString());
            SafeSetPref("username", fallbackUser.Username);
            SafeSetPref("email", fallbackUser.Email);
            SafeSetPref("user_jwt", userJwt);

            AppState.CurrentUser = fallbackUser;

            System.Diagnostics.Debug.WriteLine("[Auth] ⚠️ /getalllogin ne contient pas ce compte. Utilisation d’un profil minimal.");
            return new LoginResponse
            {
                Success = true,
                Message = "Connexion réussie",
                Token = userJwt,
                User = fallbackUser
            };
        }
        catch (Exception ex)
        {
            return new LoginResponse { Success = false, Message = $"Erreur: {ex.Message}" };
        }
    }

    // Petit helper sûr pour Preferences (évite d’éventuels soucis de thread)
    private static void SafeSetPref(string key, string value)
    {
        try
        {
            Microsoft.Maui.ApplicationModel.MainThread.BeginInvokeOnMainThread(() =>
            {
                Preferences.Set(key, value ?? string.Empty);
            });
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Auth] Preferences.Set({key}) EX: {ex.Message}");
        }
    }
     


    // ============================
    // REGISTER (via token admin)
    // ============================
    public async Task<RegisterResponse> RegisterAsync(string username, string email, string password)
    {
        try
        {
            var adminToken = await GetAdminTokenAsync();
            if (string.IsNullOrEmpty(adminToken))
            {
                return new RegisterResponse
                {
                    Success = false,
                    Message = "Impossible d'obtenir le token admin pour l'inscription"
                };
            }

            var registerRequest = new
            {
                username = username,
                password = password,
                email = email
            };

            var json = JsonSerializer.Serialize(registerRequest);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var request = new HttpRequestMessage(HttpMethod.Post, $"{API_BASE_URL}/addlogin");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", adminToken);
            request.Content = content;

            var response = await _httpClient.SendAsync(request);

            if (response.IsSuccessStatusCode)
            {
                return new RegisterResponse
                {
                    Success = true,
                    Message = "Inscription réussie",
                    User = new User
                    {
                        Username = username,
                        Email = email
                    }
                };
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                return new RegisterResponse
                {
                    Success = false,
                    Message = $"Erreur lors de l'inscription: {response.StatusCode}"
                };
            }
        }
        catch (HttpRequestException ex)
        {
            return new RegisterResponse { Success = false, Message = $"Erreur de connexion: {ex.Message}" };
        }
        catch (Exception ex)
        {
            return new RegisterResponse { Success = false, Message = $"Erreur inattendue: {ex.Message}" };
        }
    }

    // ============================
    // TOKEN ADMIN (cache mémoire)
    // ============================
    private async Task<string?> GetAdminTokenAsync()
    {
        try
        {
            // Cache 1h
            if (!string.IsNullOrEmpty(_cachedAdminToken) && DateTime.Now < _tokenExpiration)
            {
                System.Diagnostics.Debug.WriteLine("[ADMIN] Utilisation du token en cache");
                return _cachedAdminToken;
            }

            System.Diagnostics.Debug.WriteLine("[ADMIN] Récupération d'un nouveau token admin");

            // ⚠️ Identifiants admin à configurer côté API
            var loginRequest = new { username = "admin", password = "admin" };
            var json = JsonSerializer.Serialize(loginRequest);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync($"{API_BASE_URL}/login", content);
            System.Diagnostics.Debug.WriteLine($"[ADMIN] Status login admin: {response.StatusCode}");

            if (response.IsSuccessStatusCode)
            {
                var responseContent = await response.Content.ReadAsStringAsync();
                System.Diagnostics.Debug.WriteLine($"[ADMIN] Réponse: {responseContent.Substring(0, Math.Min(100, responseContent.Length))}");

                var loginResult = JsonSerializer.Deserialize<ApiLoginResponse>(responseContent, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                if (loginResult != null && !string.IsNullOrEmpty(loginResult.Token))
                {
                    _cachedAdminToken = loginResult.Token;
                    _tokenExpiration = DateTime.Now.AddHours(1);

                    System.Diagnostics.Debug.WriteLine($"[ADMIN] Token obtenu et mis en cache");
                    return loginResult.Token;
                }
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                System.Diagnostics.Debug.WriteLine($"[ADMIN] ERREUR: {errorContent}");
            }

            return null;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ADMIN] EXCEPTION: {ex.Message}");
            return null;
        }
    }

    public async Task<bool> ValidateTokenAsync(string token)
    {
        // Pas de validation serveur fournie → on vérifie juste qu'il existe
        return !string.IsNullOrEmpty(token);
    }
}
