using System;
using PlayFab;
using PlayFab.ClientModels;
using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;

public class PlayfabManager : MonoBehaviour
{
    public static PlayfabManager Instance;
    private string _user, _pass, refereeName;
    public TextMeshProUGUI loginStatus;

    private string _walletAddr;

    [Header("UI References")]
    public UIManager uiManager;

    public bool loginSuccessful = false;
    private bool isToggle = true;
    public GameObject signInText;

    private void Awake()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void OnEnable()
    {
        PlayerPrefs.DeleteAll();
        // PlayerPrefs.DeleteKey(PlayerPrefsKey.TotalCredits.ToString());

        //    Debug.Log("Total Credits: " + PlayerPrefs.GetInt(PlayerPrefsKey.TotalCredits.ToString()));

        AutoLogin();

    }

    private void AutoLogin()
    {
        if (PlayerPrefs.HasKey(PlayerPrefsKey.REMEMBER_ME.ToString()) && PlayerPrefs.GetInt(PlayerPrefsKey.REMEMBER_ME.ToString()) == 1)
        {
            Debug.Log("Remember Me is enabled.");
            if (PlayerPrefs.HasKey(PlayerPrefsKey.USERNAME.ToString()) && PlayerPrefs.HasKey(PlayerPrefsKey.PASSWORD.ToString()))
            {
                string savedUsername = PlayerPrefs.GetString(PlayerPrefsKey.USERNAME.ToString());
                string savedPassword = PlayerPrefs.GetString(PlayerPrefsKey.PASSWORD.ToString());
                Debug.Log("Attempting AutoLogin with Username: " + savedUsername);
                LoginWithPlayfab(savedUsername, savedPassword);
            }
            else
            {
                Debug.LogError("Username or Password is missing in PlayerPrefs!");
            }
        }
    }



    void Update()
    {

        if (isToggle == true && uiManager != null)
        {
            foreach (var ui_buttons in uiManager.UIButtons)
            {
                ui_buttons.enabled = true;
                ui_buttons.interactable = true;
            }
        }
        else if (isToggle == false && uiManager != null)
        {
            foreach (var ui_buttons in uiManager.UIButtons)
            {
                ui_buttons.enabled = false;
                ui_buttons.interactable = false;
            }
        }
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (loginSuccessful && scene.name == "HUB")
        {

        }
    }



    public IEnumerator CheckForReferralNotification()
    {
        bool found = false;
        while (!found)
        {
            PlayFabClientAPI.GetUserData(new GetUserDataRequest(),
                result =>
                {
                    if (result.Data != null && result.Data.ContainsKey("ReferralNotification"))
                    {
                        string notification = result.Data["ReferralNotification"].Value;
                        // Display the notification using your ReferralManager
                        // Debug.Log(notification);
                        GameObject.FindObjectOfType<ReferralManager>().ShowNotification(notification);

                        found = true;
                    }
                },
                error => Debug.LogError("Failed to get referral notification: " + error.GenerateErrorReport())
            );

            if (!found)
            {
                // Wait 5 seconds before checking again.
                yield return new WaitForSeconds(5f);
            }
        }
    }


    public void RegisterWithPlayfab(string username, string email, string password, string walletAddr, string referralCode)
    {
        // Store the wallet address for later use in OnRegisterSuccess
        _walletAddr = walletAddr;

        _user = username;
        _pass = password;
        isToggle = false;

        var request = new RegisterPlayFabUserRequest
        {
            Username = username,
            Email = email,
            Password = password,
            RequireBothUsernameAndEmail = true
        };

        PlayFabClientAPI.RegisterPlayFabUser(request, (result) => OnRegisterSuccess(result, referralCode), OnRegisterFailure);
    }


    private void OnRegisterSuccess(RegisterPlayFabUserResult result, string referralCode)
    {
        string currentUsername = result.Username;

        // Check for username mismatch before updating PlayerPrefs
        if (PlayerPrefs.HasKey(PlayerPrefsKey.USERNAME.ToString()))
        {
            string savedUsername = PlayerPrefs.GetString(PlayerPrefsKey.USERNAME.ToString());
            if (!savedUsername.Equals(currentUsername))
            {
                PlayerPrefs.DeleteAll();
                Debug.Log("PlayerPrefs reset due to username mismatch: saved username was " + savedUsername + " vs new username " + currentUsername);
            }
        }

        // Save new credentials after ensuring no conflict
        PlayerPrefs.SetString(PlayerPrefsKey.USERNAME.ToString(), currentUsername);
        PlayerPrefs.SetString(PlayerPrefsKey.PASSWORD.ToString(), _pass);

        // Generate and save the unique referral code (UserTag)
        string userTag = GenerateUserTag(currentUsername);
        SaveUserTagToPlayFab(userTag);
        PlayerPrefs.SetString(PlayerPrefsKey.USER_TAG.ToString(), userTag);

        Debug.Log("Generated and saved User Tag: " + userTag);

        // Save the wallet address (if provided) using the same logic as WalletManager.
        if (!string.IsNullOrEmpty(_walletAddr))
        {
            SaveWalletAddress(_walletAddr);
        }

        // Continue with setting referral mapping and referral processing...
        var mappingRequest = new ExecuteCloudScriptRequest
        {
            FunctionName = "SetReferralMapping",
            FunctionParameter = new
            {
                userTag = userTag,
                playFabId = result.PlayFabId
            },
            GeneratePlayStreamEvent = false
        };

        PlayFabClientAPI.ExecuteCloudScript(mappingRequest,
            mappingResult => Debug.Log("Referral mapping set in TitleData."),
            mappingError => Debug.LogError("Failed to set referral mapping: " + mappingError.GenerateErrorReport())
        );

        if (!string.IsNullOrEmpty(referralCode))
        {
            ProcessReferral(referralCode, currentUsername);
        }

        StartCoroutine(LoadNextLevel(0.5f));
    }


    private void SaveWalletAddress(string walletAddress)
    {
        var request = new UpdateUserDataRequest
        {
            Data = new Dictionary<string, string>
        {
            { "WalletAddress", walletAddress }
        }
        };

        PlayFabClientAPI.UpdateUserData(request,
            result =>
            {
                Debug.Log("Wallet address saved successfully in PlayFab!");
                PlayerPrefs.SetString("WALLET_ADDRESS", walletAddress);
            },
            error => Debug.LogError("Failed to save wallet address: " + error.GenerateErrorReport())
        );
    }



    private void ProcessReferral(string referralCode, string refereeUsername)
    {
        int bonusValue = 50;

        var request = new ExecuteCloudScriptRequest
        {
            FunctionName = "processReferral",
            FunctionParameter = new
            {
                referralCode = referralCode,
                bonusScore = bonusValue,
                refereeUsername = refereeUsername
            },
            GeneratePlayStreamEvent = true
        };

        PlayFabClientAPI.ExecuteCloudScript(request,
            result =>
            {
                // Expecting a JSON object in FunctionResult
                var functionResult = result.FunctionResult as Newtonsoft.Json.Linq.JObject;
                if (functionResult != null && functionResult["success"].ToString().ToLower() == "true")
                {
                    // Display the notification to the referrer using your ReferralManager
                    // ReferralManager.Instance.ShowNotification("You got +50 token for referring " + functionResult["refereeUsername"]);
                    refereeName = (string)functionResult["refereeUsername"];
                }
                else
                {
                    Debug.Log("Referral processing result: " + result.FunctionResult);
                }
            },
            error => Debug.LogError("Referral processing failed: " + error.GenerateErrorReport())
        );
    }


    private void OnRegisterFailure(PlayFabError error)
    {
        isToggle = true;
        Debug.LogError("Registration failed: " + error.GenerateErrorReport());
        uiManager.registerStatus.text = "Registration failed: " + error.ErrorMessage;
    }

    public void LoginWithPlayfab(string username, string password)
    {
        _pass = password;

        var request = new LoginWithPlayFabRequest
        {
            Username = username,
            Password = password,
            InfoRequestParameters = new GetPlayerCombinedInfoRequestParams
            {
                GetUserAccountInfo = true
            }
        };

        loginStatus.text = "Verifying Player...";
        isToggle = false;

        PlayFabClientAPI.LoginWithPlayFab(request, OnLoginSuccess, OnLoginFailure);
    }


    private void OnLoginSuccess(LoginResult result)
    {
        string currentUsername = result.InfoResultPayload.AccountInfo.Username;

        // Check if a different username is stored
        if (PlayerPrefs.HasKey(PlayerPrefsKey.USERNAME.ToString()))
        {
            string savedUsername = PlayerPrefs.GetString(PlayerPrefsKey.USERNAME.ToString());
            if (!savedUsername.Equals(currentUsername))
            {
                PlayerPrefs.DeleteAll();
                Debug.Log("PlayerPrefs reset due to username mismatch: saved username was " + savedUsername + " vs new username " + currentUsername);
            }
        }

        // Now, save the new credentials
        PlayerPrefs.SetString(PlayerPrefsKey.USERNAME.ToString(), currentUsername);
        PlayerPrefs.SetString(PlayerPrefsKey.PASSWORD.ToString(), _pass);

        loginSuccessful = true;
        signInText.SetActive(true);
        Debug.Log("Login successful!");
        uiManager.loginStatus.text = "Login successful!";

        // Continue with fetching user data and other logic...
        FetchUserTagFromPlayFab(userTag =>
        {
            if (string.IsNullOrEmpty(userTag))
            {
                userTag = GenerateUserTag(currentUsername);
                SaveUserTagToPlayFab(userTag);
            }
            PlayerPrefs.SetString(PlayerPrefsKey.USER_TAG.ToString(), userTag);
            Debug.Log("User Tag: " + userTag);

            // Update referral mapping via CloudScript
            var mappingUpdateRequest = new ExecuteCloudScriptRequest
            {
                FunctionName = "UpdateReferralMapping",
                FunctionParameter = new
                {
                    userTag = userTag,
                    playFabId = result.InfoResultPayload.AccountInfo.PlayFabId
                },
                GeneratePlayStreamEvent = false
            };

            PlayFabClientAPI.ExecuteCloudScript(mappingUpdateRequest,
                mappingResult => Debug.Log("Referral mapping updated on login."),
                mappingError => Debug.LogError("Failed to update referral mapping: " + mappingError.GenerateErrorReport())
            );
        });

        loginStatus.text = "Login Successful";
        StartCoroutine(LoadPortal(0.1f));
    }


    private void OnLoginFailure(PlayFabError error)
    {
        Debug.LogError("Login failed: " + error.GenerateErrorReport());
        uiManager.loginStatus.text = "Login failed: " + error.ErrorMessage;
        isToggle = true;
        signInText.SetActive(false);
        PlayerPrefs.DeleteAll();
    }



    public void LoginWithGooglePlayfab(string email, string fullName)
    {
        // Use the last part of the full name as surname (or fallback to full name)
        string[] nameParts = fullName.Split(' ');
        string surname = nameParts.Length > 1 ? nameParts[nameParts.Length - 1] : fullName;

        // Use a default/fixed password (or an OAuth token) for Google logins.
        string defaultPassword = "DefaultPass123!";

        var request = new LoginWithEmailAddressRequest
        {
            Email = email,
            Password = defaultPassword,
            InfoRequestParameters = new GetPlayerCombinedInfoRequestParams
            {
                GetUserAccountInfo = true
            }
        };

        PlayFabClientAPI.LoginWithEmailAddress(request,
            result =>
            {
                Debug.Log("PlayFab Login Successful with Google Email!");

                // Optionally update the PlayFab display name to the Google surname.
                UpdatePlayFabGoogleUsername(result.PlayFabId, surname);

                // Continue with standard post-login flow.
                OnGoogleLoginSuccess(result, surname);
            },
            error =>
            {
                Debug.LogError("PlayFab Login Failed! Attempting registration...");
                // If login fails (user not found), register the user.
                RegisterGoogleUser(email, surname);
            });
    }

    private void OnGoogleLoginSuccess(LoginResult result, string surname)
    {
        string currentUsername = result.InfoResultPayload.AccountInfo.Username;
        PlayerPrefs.SetString(PlayerPrefsKey.USERNAME.ToString(), currentUsername);
        PlayerPrefs.SetString(PlayerPrefsKey.PASSWORD.ToString(), "DefaultPass123!");

        // Set loginSuccessful to true as soon as the user is successfully authenticated.
        loginSuccessful = true;
        signInText.SetActive(true);
        uiManager.loginStatus.text = "Login successful!";

        // Proceed with tag fetching and updating referral mapping.
        FetchUserTagFromPlayFab(userTag =>
        {
            if (string.IsNullOrEmpty(userTag))
            {
                userTag = GenerateUserTag(currentUsername);
                SaveUserTagToPlayFab(userTag);
            }
            PlayerPrefs.SetString(PlayerPrefsKey.USER_TAG.ToString(), userTag);
            Debug.Log("User Tag: " + userTag);

            var mappingUpdateRequest = new ExecuteCloudScriptRequest
            {
                FunctionName = "UpdateReferralMapping",
                FunctionParameter = new
                {
                    userTag = userTag,
                    playFabId = result.InfoResultPayload.AccountInfo.PlayFabId
                },
                GeneratePlayStreamEvent = false
            };
            PlayFabClientAPI.ExecuteCloudScript(mappingUpdateRequest,
                mappingResult => Debug.Log("Referral mapping updated on login."),
                mappingError => Debug.LogError("Failed to update referral mapping: " + mappingError.GenerateErrorReport())
            );

            // Load the portal scene as in your standard flow.
            StartCoroutine(LoadPortal(0.1f));
        });
    }


    public void RegisterGoogleUser(string email, string surname)
    {
        string defaultPassword = "DefaultPass123!";

        var request = new RegisterPlayFabUserRequest
        {
            Email = email,
            Password = defaultPassword,
            Username = surname, // Set the PlayFab username as the surname
            RequireBothUsernameAndEmail = true
        };

        PlayFabClientAPI.RegisterPlayFabUser(request,
            result =>
            {
                Debug.Log("PlayFab Registration Successful with Google Credentials!");
                OnGoogleRegisterSuccess(result);
            },
            error =>
            {
                Debug.LogError("Registration failed: " + error.GenerateErrorReport());
            });
    }

    private void OnGoogleRegisterSuccess(RegisterPlayFabUserResult result)
    {
        string currentUsername = result.Username;
        PlayerPrefs.SetString(PlayerPrefsKey.USERNAME.ToString(), currentUsername);
        PlayerPrefs.SetString(PlayerPrefsKey.PASSWORD.ToString(), "DefaultPass123!");

        // Generate a unique UserTag and store it both on PlayFab and locally.
        string userTag = GenerateUserTag(currentUsername);
        SaveUserTagToPlayFab(userTag);
        PlayerPrefs.SetString(PlayerPrefsKey.USER_TAG.ToString(), userTag);
        Debug.Log("Generated and saved User Tag: " + userTag);

        // Set the referral mapping for the new user.
        var mappingRequest = new ExecuteCloudScriptRequest
        {
            FunctionName = "SetReferralMapping",
            FunctionParameter = new
            {
                userTag = userTag,
                playFabId = result.PlayFabId
            },
            GeneratePlayStreamEvent = false
        };

        PlayFabClientAPI.ExecuteCloudScript(mappingRequest,
            mappingResult => Debug.Log("Referral mapping set in TitleData."),
            mappingError => Debug.LogError("Failed to set referral mapping: " + mappingError.GenerateErrorReport())
        );

        // Proceed with the standard flow that moves to the next scene.
        StartCoroutine(LoadNextLevel(0.5f));
    }


    private void UpdatePlayFabGoogleUsername(string playFabId, string surname)
    {
        var request = new UpdateUserTitleDisplayNameRequest
        {
            DisplayName = surname
        };

        PlayFabClientAPI.UpdateUserTitleDisplayName(request,
            result => Debug.Log($"Username updated to: {surname}"),
            error => Debug.LogError("Failed to update username: " + error.GenerateErrorReport())
        );
    }

    public void LoginWithTwitterPlayfab(TwitterUserProfile profile)
    {
        // Use Twitter's unique id as the custom ID.
        string customId = profile.id;

        var request = new LoginWithCustomIDRequest
        {
            CustomId = customId,
            CreateAccount = true, // Automatically creates an account if one doesn't exist.
            InfoRequestParameters = new GetPlayerCombinedInfoRequestParams
            {
                GetUserAccountInfo = true
            }
        };

        PlayFabClientAPI.LoginWithCustomID(request,
            result =>
            {
                Debug.Log("PlayFab Login Successful with Twitter credentials!");

                // Update the display name to Twitter's username (or handle)
                UpdatePlayFabTwitterUsername(result.PlayFabId, profile.username);

                // Continue with the common post-login flow.
                OnTwitterLoginSuccess(result, profile);
            },
            error =>
            {
                Debug.LogError("PlayFab Twitter login failed: " + error.GenerateErrorReport());
            });
    }

    private void OnTwitterLoginSuccess(LoginResult result, TwitterUserProfile profile)
    {
        // For a custom ID login, you might not have a password,
        // but we still store the username for consistency.
        string currentUsername = result.InfoResultPayload.AccountInfo.Username;
        PlayerPrefs.SetString(PlayerPrefsKey.USERNAME.ToString(), currentUsername);
        // Optionally, set a default or blank password.
        PlayerPrefs.SetString(PlayerPrefsKey.PASSWORD.ToString(), "");

        // Set the login successful flag and update UI elements.
        loginSuccessful = true;
        signInText.SetActive(true);
        uiManager.loginStatus.text = "Login successful!";

        // Use your common logic to fetch or generate a UserTag.
        FetchUserTagFromPlayFab(userTag =>
        {
            if (string.IsNullOrEmpty(userTag))
            {
                userTag = GenerateUserTag(currentUsername);
                SaveUserTagToPlayFab(userTag);
            }
            PlayerPrefs.SetString(PlayerPrefsKey.USER_TAG.ToString(), userTag);
            Debug.Log("User Tag: " + userTag);

            // Update referral mapping via CloudScript.
            var mappingUpdateRequest = new ExecuteCloudScriptRequest
            {
                FunctionName = "UpdateReferralMapping",
                FunctionParameter = new
                {
                    userTag = userTag,
                    playFabId = result.InfoResultPayload.AccountInfo.PlayFabId
                },
                GeneratePlayStreamEvent = false
            };

            PlayFabClientAPI.ExecuteCloudScript(mappingUpdateRequest,
                mappingResult => Debug.Log("Referral mapping updated on login."),
                mappingError => Debug.LogError("Failed to update referral mapping: " + mappingError.GenerateErrorReport())
            );

            // Load the next scene using your existing coroutine.
            StartCoroutine(LoadPortal(0.1f));
        });
    }

    private void UpdatePlayFabTwitterUsername(string playFabId, string twitterUsername)
    {
        var request = new UpdateUserTitleDisplayNameRequest
        {
            DisplayName = twitterUsername
        };

        PlayFabClientAPI.UpdateUserTitleDisplayName(request,
            result => Debug.Log($"DisplayName updated to: {twitterUsername}"),
            error => Debug.LogError("Failed to update DisplayName: " + error.GenerateErrorReport())
        );
    }





    public void SendPasswordResetEmail(TMP_InputField emailInputField)
    {
        string email = emailInputField.text;
        Debug.Log(email);

        if (string.IsNullOrEmpty(email))
        {
            uiManager.statusText.text = "Please enter your email.";
            return;
        }

        var request = new SendAccountRecoveryEmailRequest
        {
            Email = email,
            TitleId = PlayFabSettings.TitleId
        };

        PlayFabClientAPI.SendAccountRecoveryEmail(request, OnPasswordResetSuccess, OnPasswordResetFailure);
    }

    private void OnPasswordResetSuccess(SendAccountRecoveryEmailResult result)
    {
        uiManager.statusText.text = "Password reset email sent. Check your inbox!";
    }

    private void OnPasswordResetFailure(PlayFabError error)
    {
        uiManager.statusText.text = "Error: " + error.ErrorMessage;
        Debug.LogError("Password Reset Error: " + error.GenerateErrorReport());
    }




    private void ShowReferralNotification()
    {
        PlayFabClientAPI.GetUserData(new GetUserDataRequest(),
    result =>
    {
        if (result.Data != null && result.Data.ContainsKey("ReferralNotification"))
        {
            string notification = result.Data["ReferralNotification"].Value;
            // Show the notification in your ReferralManager UI
            GameObject.FindObjectOfType<ReferralManager>().ShowNotification(notification);
            // Optionally clear the notification after displaying it
        }
    },
    error => Debug.LogError("Failed to get referral notification: " + error.GenerateErrorReport())
);

    }

    private string GenerateUserTag(string username)
    {
        string magicWord = "mgwd";
        string randomCode = UnityEngine.Random.Range(10, 99).ToString();
        string randomSuffix = Guid.NewGuid().ToString("N").Substring(0, 2);
        return $"{username}.{magicWord}.{randomCode}#{randomSuffix}";
    }

    private void SaveUserTagToPlayFab(string userTag)
    {
        var request = new UpdateUserDataRequest
        {
            Data = new Dictionary<string, string> { { "UserTag", userTag } }
        };

        PlayFabClientAPI.UpdateUserData(request,
            result => Debug.Log("UserTag saved successfully in PlayFab."),
            error => Debug.LogError("Failed to save UserTag: " + error.GenerateErrorReport())
        );
    }

    private void FetchUserTagFromPlayFab(Action<string> onSuccess)
    {
        PlayFabClientAPI.GetUserData(new GetUserDataRequest(),
            result =>
            {
                if (result.Data != null && result.Data.ContainsKey("UserTag"))
                {
                    onSuccess(result.Data["UserTag"].Value);
                }
                else
                {
                    onSuccess(null);
                }
            },
            error =>
            {
                Debug.LogError("Failed to retrieve UserTag: " + error.GenerateErrorReport());
                onSuccess(null);
            }
        );
    }

    IEnumerator LoadPortal(float t)
    {
        uiManager.DisablePanels();

        yield return new WaitForSeconds(t);
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex + 1);
    }

    IEnumerator LoadNextLevel(float t)
    {
        yield return new WaitForSeconds(t);
        uiManager.DisablePanels();
        LoginWithPlayfab(PlayerPrefs.GetString(PlayerPrefsKey.USERNAME.ToString()), PlayerPrefs.GetString(PlayerPrefsKey.PASSWORD.ToString()));
    }
}
