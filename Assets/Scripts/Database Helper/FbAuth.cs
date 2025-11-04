// using UnityEngine;
// using UnityEngine.UI;
// using TMPro;
// using Facebook.Unity;
// using PlayFab;
// using PlayFab.ClientModels;
// using System.Collections.Generic;
// using UnityEngine.SceneManagement;
// using System.Collections;
// using System;

// public class FbAuth : MonoBehaviour
// {
//     public string titleId = "your_title_id";
//     public TextMeshProUGUI fbName;
//     public Image profilePic;

//     public static FbAuth Instance;

//     public UIManager uiManager;

//     public bool isUIToggled = true;
//     private bool isLoginSuccessful = false;

//     private void Awake()
//     {
//         FB.Init(SetInit, onHideUnity);
//         if (!FB.IsInitialized)
//         {
//             FB.Init(() =>
//             {
//                 if (FB.IsInitialized)
//                 {
//                     FB.ActivateApp();
//                 }
//                 else
//                 {
//                     Debug.Log("Failed to Initialize the Facebook SDK");
//                 }
//             },
//             isGameShown =>
//             {
//                 if (!isGameShown)
//                 {
//                     Time.timeScale = 0;
//                 }
//                 else
//                 {
//                     Time.timeScale = 1;
//                 }
//             });
//         }
//         else
//         {
//             FB.ActivateApp();
//         }

//         if (Instance == null)
//         {
//             Instance = this;
//             DontDestroyOnLoad(gameObject);
//         }
//         else
//         {
//             Destroy(gameObject);
//         }

//         SceneManager.sceneLoaded += OnSceneLoaded;
//     }

//     public void StatusCheck()
//     {
//         GameObject.Find("Status").GetComponent<TextMeshProUGUI>().text = "Still In Development...";
//     }

//     private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
//     {
//         if (isLoginSuccessful == false && scene.name == "HUB")
//         {
//             SceneManager.sceneLoaded -= OnSceneLoaded;
//             Destroy(gameObject);
//         }
//     }

//     private void Update()
//     {
//         if (isUIToggled == true)
//         {

//             foreach (var uiBtn in uiManager.UIButtons)
//             {
//                 // Debug.Log("UI is toggled = true");
//                 uiBtn.enabled = true;
//                 uiBtn.interactable = true;
//             }
//         }
//         else
//         {
//             foreach (var uiBtn in uiManager.UIButtons)
//             {
//                 // Debug.Log("UI is toggled = false");
//                 uiBtn.enabled = false;
//                 uiBtn.interactable = false;
//             }
//         }

//     }

    
//     private void onHideUnity(bool isGameShown)
//     {
//         if (!isGameShown)
//         {
//             Time.timeScale = 0;
//         }
//         else
//         {
//             Time.timeScale = 1;
//         }
//     }

//     private void SetInit()
//     {
//         if (FB.IsLoggedIn)
//         {
//             Debug.Log("FB is logged in");
//             string s = "client token " + FB.ClientToken + " User ID " + AccessToken.CurrentAccessToken.UserId;
//         }
//         else
//         {
//             Debug.Log("FB is not logged in");
//         }
//     }

//     public void FacebookLogin()
//     {
//         isUIToggled = false;
//         uiManager.DisablePanels();
//         FB.LogInWithReadPermissions(new List<string> { "public_profile", "email" }, Res =>
//         {
//             if (FB.IsLoggedIn)
//             {


//                 FetchFacebookFirstName();
//             }
//         });
//     }

//     private void FetchFacebookFirstName()
//     {
//         FB.API("/me?fields=first_name", HttpMethod.GET, result =>
//         {
//             if (result.Error == null)
//             {
//                 string firstName = result.ResultDictionary["first_name"].ToString();
//                 LoginWithPlayFab(firstName);
//             }
//             else
//             {
//                 Debug.Log("Error fetching Facebook first name: " + result.Error);
//             }
//         });
//     }

//     public void LoginWithPlayFab(string firstName)
//     {
//         PlayFabClientAPI.LoginWithFacebook(new LoginWithFacebookRequest
//         {
//             TitleId = titleId,
//             AccessToken = AccessToken.CurrentAccessToken.TokenString,
//             CreateAccount = true
//         },
//         result =>
//         {
//             isLoginSuccessful = true;

//             Debug.Log("PlayFab login successful!");
//             SetDisplayName(firstName); // Set the Facebook first name as the PlayFab display name
//         },
//         error =>
//         {
//             Debug.Log("PlayFab login failed: " + error.GenerateErrorReport());
//             isLoginSuccessful = false;
//             isUIToggled = true;
//             uiManager.EnablePanels();
//         });
//     }

//     private void SetDisplayName(string displayName)
//     {
//         PlayFabClientAPI.UpdateUserTitleDisplayName(new UpdateUserTitleDisplayNameRequest
//         {
//             DisplayName = displayName
//         },
//         result =>
//         {
//             Debug.Log("Display name updated successfully: " + result.DisplayName);

//             PlayfabManager.Instance.loginSuccessful = true;

//             StartCoroutine(LoadPortal(.1f));

//         },
//         error =>
//         {
//             Debug.Log("Failed to update display name: " + error.GenerateErrorReport());
//         });
//     }

//     IEnumerator LoadPortal(float t)
//     {
//         // uiManager.DisablePanels();
//         yield return new WaitForSeconds(t);
//         SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex + 1);
//     }
// }






















// // private void DealWithFBMenus(bool isLoggedIn)
// // {
// //     if (isLoggedIn)
// //     {
// //         FB.API("/me?fields=first_name", HttpMethod.GET, DisplayUsername);
// //         FB.API("/me/picture?type=square&height=128&width=128", HttpMethod.GET, DisplayProfilePic);
// //     }
// //     else
// //     {
// //         fbName.text = "";
// //         profilePic.sprite = null;
// //     }
// // }

// // private void DisplayUsername(IGraphResult result)
// // {
// //     if (result.Error == null)
// //     {
// //         IDictionary<string, object> profile = result.ResultDictionary;
// //         fbName.text = profile["first_name"].ToString();
// //     }
// //     else
// //     {
// //         Debug.Log(result.Error);
// //     }
// // }

// // private void DisplayProfilePic(IGraphResult result)
// // {
// //     if (result.Texture != null)
// //     {
// //         profilePic.sprite = Sprite.Create(result.Texture, new Rect(0, 0, 128, 128), new Vector2());
// //     }
// //     else
// //     {
// //         Debug.Log(result.Error);
// //     }
// // }



// // private void AuthCallback(ILoginResult result)
// // {
// //     if (FB.IsLoggedIn)
// //     {
// //         SetInit();
// //         var aToken = AccessToken.CurrentAccessToken;

// //         Debug.Log(aToken.UserId);

// //         foreach (string perm in aToken.Permissions)
// //         {
// //             Debug.Log(perm);
// //         }
// //     }
// //     else
// //     {
// //         Debug.Log("FB is not logged in");
// //     }
// // }

// //     public void FacebookLogout()
// //     {
// //         StartCoroutine(LoggingOut());
// //     }

// //     IEnumerator LoggingOut()
// //     {
// //         FB.LogOut();

// //         while (FB.IsLoggedIn)
// //         {
// //             Debug.Log("Logging out...");
// //             yield return null;
// //         }
// //         Debug.Log("Logged out");
// //         if (profilePic != null)
// //             profilePic.sprite = null;
// //         if (fbName != null)
// //             fbName.text = "";
// //     }

