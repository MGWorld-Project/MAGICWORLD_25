using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class UIManager : MonoBehaviour
{
	public GameObject registerPanel;
	public GameObject loginPanel;
	public GameObject metaMaskPanel, resetPasswordPanel;

	[SerializeField] private Button _loginButton, _registrationButton;

	public Toggle rememberMeToggle; // Reference to the Toggle UI element

	public TMP_InputField usernameLoginInput, passwordLoginInput;
	public TMP_InputField referralCodeInput; // new referral input field


	public TMP_InputField usernameRegisterInput, walletInput,
		emailRegisterInput, passwordRegisterInput, confirmRegisterInput;


	public TextMeshProUGUI loginStatus, registerStatus;

	public Button[] UIButtons;

	public TMP_InputField emailInputField;
	public TextMeshProUGUI statusText;

	private void Start()
	{
		// PlayerPrefs.DeleteAll();
		// Debug.Log("PlayerPrefs.Delete()");
		// // Load the saved toggle state
		if (PlayerPrefs.HasKey(PlayerPrefsKey.REMEMBER_ME.ToString()))
		{
			bool rememberMe = PlayerPrefs.GetInt(PlayerPrefsKey.REMEMBER_ME.ToString()) == 1;
			rememberMeToggle.isOn = rememberMe;
		}
	}

	public void OnRememberMeToggleChanged()
	{
		// Save the toggle state
		PlayerPrefs.SetInt(PlayerPrefsKey.REMEMBER_ME.ToString(), rememberMeToggle.isOn ? 1 : 0);
		PlayerPrefs.Save();
		Debug.Log("RememberMe value toggled: "+PlayerPrefs.GetInt(PlayerPrefsKey.REMEMBER_ME.ToString()));
	}


	public void CloseTab()
	{
		registerPanel.SetActive(false);
		loginPanel.SetActive(true);

	}

	public void CloseMetaMaskTab()
	{
		metaMaskPanel.SetActive(false);
		loginPanel.SetActive(true);
	}

	public void RegisterTab()
	{
		registerPanel.SetActive(true);
		loginPanel.SetActive(false);
	}

	public void ToggleMetaMask()
	{
		loginPanel.SetActive(false);
		metaMaskPanel.SetActive(true);
	}

	public void LoginWithEmail()
	{
		string username = usernameLoginInput.text;
		string password = passwordLoginInput.text;

		if (!string.IsNullOrEmpty(username) && !string.IsNullOrEmpty(password))
		{
			// loginStatus.text = "Loading...";
			_loginButton.GetComponent<Button>().interactable = false;
			PlayfabManager.Instance.LoginWithPlayfab(username, password);

		}
		else
		{
			loginStatus.text = "Please fill in all fields.";
		}
	}

	public void RegisterWithEmail()
	{
		if (passwordRegisterInput.text == confirmRegisterInput.text)
		{
			string username = usernameRegisterInput.text;
			string walletAddress = walletInput.text;
			string email = emailRegisterInput.text;
			string password = passwordRegisterInput.text;
			string referralCode = referralCodeInput.text; // Capture the referral code

			if (!string.IsNullOrEmpty(username) && !string.IsNullOrEmpty(email) &&
				!string.IsNullOrEmpty(password) && !string.IsNullOrEmpty(walletAddress))
			{
				registerStatus.text = "Registration Successful";
				_registrationButton.interactable = false;
				// Pass the referral code along with other registration details
				PlayfabManager.Instance.RegisterWithPlayfab(username, email, password, walletAddress, referralCode);
			}
			else
			{
				registerStatus.text = "Please fill in all fields.";
			}
		}
		else
		{
			registerStatus.text = "Password does not match.";
		}
	}


	public void DisablePanels()
	{
		registerPanel.SetActive(false);
		loginPanel.SetActive(false);
		metaMaskPanel.SetActive(false);
	}

	public void EnablePanels()
	{
		registerPanel.SetActive(true);
		loginPanel.SetActive(true);
		metaMaskPanel.SetActive(true);
	}

	public void DisablePanelsPassUX()
	{
		loginPanel.SetActive(false);
	}

	public void EnablePanelsPassUX()
	{
		loginPanel.SetActive(true);
		
	}

	public void SkipLogin()
	{
		foreach (var ui_buttons in UIButtons)
		{
			ui_buttons.enabled = false;
			ui_buttons.interactable = false;
		}
		loginStatus.text = "Skipping Login";
		PlayfabManager.Instance.loginSuccessful = false;
		PlayerPrefs.DeleteAll();

		SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex + 1);
	}

	public void OnForgetPassword()
	{
		statusText.text = "Sending password reset email...";
		PlayfabManager.Instance.SendPasswordResetEmail(emailInputField);
	}

	public void OnOpenPasswordTabOpen()
	{
		resetPasswordPanel.SetActive(true);
		DisablePanelsPassUX();

	}

	public void OnPasswordTabClose()
	{
		resetPasswordPanel.SetActive(false);
		EnablePanelsPassUX();
	}

}
