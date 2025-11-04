using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using TMPro;
using System.Numerics;

public class ClaimTokenHandler : MonoBehaviour
{
    [Header("API Configuration")]
    private string serverUrl = "https://magic-world-token-production.up.railway.app/api/tokens/distribute";
    private string apiKey = "mwt_f0a18844d6b0cb82d71f02a9455b09a8ac9dfb8d4915c1c2fb2c06ab436fee32";

    [Header("UI References")]
    [SerializeField] private TMP_InputField addressInputField;
    [SerializeField] private TMP_InputField withdrawalAmountInputField;
    [SerializeField] private TextMeshProUGUI tokenStatusText;

    [Header("Token Configuration")]
    [SerializeField] private string tokenType = "Play2WorkPop(CA)";
    [SerializeField] private string tokenAddress = "0xD63A174185E7a7e0E0B3B7189A20eFD2fe0a0234";
    [SerializeField] private int minimumWithdrawalAmount = 100;
    [SerializeField] private int vaultType = 0; // 0=PLAYER_TASKS, 1=SOCIAL_FOLLOWERS, 2=SOCIAL_POSTERS, 3=ECOSYSTEM_FUND
    [SerializeField] private int tokenDecimals = 5; // Most ERC20 tokens use 18 decimals

    [Header("Settings")]
    [SerializeField] private int fps = 60;
    [SerializeField] private int maxRetryAttempts = 3;
    [SerializeField] private float retryDelay = 2f;

    // PlayerPrefs keys for tracking withdrawals
    private const string LIFETIME_WITHDRAWN_KEY = "LifetimeWithdrawn";

    private bool isProcessingClaim = false;

    #region Unity Lifecycle
    private void Start()
    {
        Application.targetFrameRate = fps;

        // Set up input field placeholder
        if (withdrawalAmountInputField != null)
        {
            withdrawalAmountInputField.contentType = TMP_InputField.ContentType.IntegerNumber;
            withdrawalAmountInputField.placeholder.GetComponent<TextMeshProUGUI>().text = $"Min: {minimumWithdrawalAmount}";
        }
    }
    #endregion

    #region Public Methods
    /// <summary>
    /// Main method to initiate token claim/withdrawal
    /// Called from UI button
    /// </summary>
    public void ClaimToken()
    {
        if (isProcessingClaim)
        {
            UpdateStatus("Claim already in progress...");
            return;
        }

        // Validate inputs
        if (!ValidateInputs(out string walletAddress, out int withdrawalAmount))
        {
            return;
        }

        // Check if player has enough points
        CheckBalanceAndWithdraw(walletAddress, withdrawalAmount);
    }

    /// <summary>
    /// Sets the withdrawal amount to player's full available balance
    /// Useful for "Withdraw All" button
    /// </summary>
    public void SetWithdrawalToMaximum()
    {
        if (CreditSystem.Instance == null || withdrawalAmountInputField == null)
        {
            return;
        }

        CreditSystem.Instance.GetPoints(
            onSuccess: (points) =>
            {
                withdrawalAmountInputField.text = points.ToString();
            },
            onFailure: (error) =>
            {
                Debug.LogError($"Failed to get available points: {error}");
            }
        );
    }

    /// <summary>
    /// Check if withdrawal amount is valid
    /// </summary>
    public void ValidateWithdrawalAmount()
    {
        if (withdrawalAmountInputField == null) return;

        if (int.TryParse(withdrawalAmountInputField.text, out int amount))
        {
            if (amount < minimumWithdrawalAmount)
            {
                UpdateStatus($"Minimum withdrawal: {minimumWithdrawalAmount} points");
            }
            else
            {
                UpdateStatus("Ready to withdraw");
            }
        }
    }

    /// <summary>
    /// Get lifetime withdrawn amount
    /// </summary>
    public int GetLifetimeWithdrawn()
    {
        return PlayerPrefs.GetInt(LIFETIME_WITHDRAWN_KEY, 0);
    }
    #endregion

    #region Private Methods - Validation
    private bool ValidateInputs(out string walletAddress, out int withdrawalAmount)
    {
        walletAddress = string.Empty;
        withdrawalAmount = 0;

        // Validate wallet address
        if (addressInputField == null || string.IsNullOrWhiteSpace(addressInputField.text))
        {
            UpdateStatus("Error: Please enter a valid wallet address");
            Debug.LogError("Wallet address is empty");
            return false;
        }

        walletAddress = addressInputField.text.Trim();

        // Basic Ethereum address validation (0x followed by 40 hex characters)
        if (!walletAddress.StartsWith("0x") || walletAddress.Length != 42)
        {
            UpdateStatus("Error: Invalid wallet address format");
            Debug.LogError("Invalid wallet address format");
            return false;
        }

        // Validate withdrawal amount
        if (withdrawalAmountInputField == null || string.IsNullOrWhiteSpace(withdrawalAmountInputField.text))
        {
            UpdateStatus("Error: Please enter withdrawal amount");
            Debug.LogError("Withdrawal amount is empty");
            return false;
        }

        if (!int.TryParse(withdrawalAmountInputField.text, out withdrawalAmount))
        {
            UpdateStatus("Error: Invalid withdrawal amount");
            Debug.LogError("Withdrawal amount is not a valid number");
            return false;
        }

        if (withdrawalAmount < minimumWithdrawalAmount)
        {
            UpdateStatus($"Error: Minimum withdrawal is {minimumWithdrawalAmount} points");
            Debug.LogError($"Withdrawal amount below minimum: {withdrawalAmount} < {minimumWithdrawalAmount}");
            return false;
        }

        // Validate CreditSystem
        if (CreditSystem.Instance == null)
        {
            UpdateStatus("Error: Credit system not available");
            Debug.LogError("CreditSystem instance not found");
            return false;
        }

        return true;
    }
    #endregion

    #region Private Methods - Withdrawal Process
    private void CheckBalanceAndWithdraw(string walletAddress, int withdrawalAmount)
    {
        UpdateStatus("Checking available balance...");

        CreditSystem.Instance.GetPoints(
            onSuccess: (availablePoints) =>
            {
                Debug.Log($"Player has {availablePoints} points available, requesting {withdrawalAmount}");

                if (availablePoints < withdrawalAmount)
                {
                    UpdateStatus($"Error: Insufficient balance. Available: {availablePoints}, Requested: {withdrawalAmount}");
                    Debug.LogWarning($"Insufficient points. Have {availablePoints}, need {withdrawalAmount}");
                    return;
                }

                // Proceed with withdrawal
                StartCoroutine(ProcessWithdrawal(walletAddress, withdrawalAmount));
            },
            onFailure: (error) =>
            {
                UpdateStatus("Error: Failed to retrieve balance");
                Debug.LogError($"Failed to fetch player points: {error}");
            }
        );
    }

    private IEnumerator ProcessWithdrawal(string walletAddress, int withdrawalAmount)
    {
        isProcessingClaim = true;
        UpdateStatus($"Processing withdrawal of {withdrawalAmount} tokens...");

        // Get user tag from PlayerPrefs for API call
        string userTag = PlayerPrefs.GetString(PlayerPrefsKey.USER_TAG.ToString(), "defaultUserTag");

        // Send claim request to server
        yield return StartCoroutine(SendClaimRequest(
            userTag,
            walletAddress,
            withdrawalAmount,
            1
        ));

        isProcessingClaim = false;
    }

    private IEnumerator SendClaimRequest(
        string userTag,
        string walletAddress,
        int amount,
        int attempt)
    {
        Debug.Log($"Attempt {attempt}/{maxRetryAttempts}: Sending token claim request for {amount} tokens...");
        UpdateStatus($"Sending request (Attempt {attempt}/{maxRetryAttempts})...");

        // Convert amount to wei (considering token decimals)
        string amountInWei = ConvertToWei(amount, tokenDecimals);
        Debug.Log($"Converted {amount} tokens to {amountInWei} wei (decimals: {tokenDecimals})");

        // Create request payload for /api/tokens/distribute endpoint
        TokenDistributionRequest requestData = new TokenDistributionRequest(
            vaultType, // 0=PLAYER_TASKS, 1=SOCIAL_FOLLOWERS, 2=SOCIAL_POSTERS, 3=ECOSYSTEM_FUND
            new string[] { walletAddress }, // recipients array
            new string[] { amountInWei }, // amounts array in wei
            tokenAddress // token contract address
        );

        string jsonData = JsonUtility.ToJson(requestData);
        Debug.Log($"Request Payload: {jsonData}");
        Debug.Log($"Sending to URL: {serverUrl}");

        using (UnityWebRequest request = new UnityWebRequest(serverUrl, "POST"))
        {
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonData);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            // Add API key header
            if (!string.IsNullOrEmpty(apiKey))
            {
                request.SetRequestHeader("X-API-Key", apiKey);
            }

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                HandleSuccessfulClaim(request.downloadHandler.text, amount);
            }
            else
            {
                yield return StartCoroutine(HandleFailedClaim(
                    request,
                    userTag,
                    walletAddress,
                    amount,
                    attempt
                ));
            }
        }
    }

    /// <summary>
    /// Convert token amount to wei (smallest unit) considering token decimals
    /// </summary>
    private string ConvertToWei(int amount, int decimals)
    {
        // For most ERC20 tokens: amount * 10^decimals
        System.Numerics.BigInteger weiAmount = System.Numerics.BigInteger.Parse(amount.ToString());
        System.Numerics.BigInteger multiplier = System.Numerics.BigInteger.Pow(10, decimals);
        System.Numerics.BigInteger result = weiAmount * multiplier;

        return result.ToString();
    }

    private void HandleSuccessfulClaim(string responseText, int amount)
    {
        Debug.Log($"✓ Token claim successful: {responseText}");
        UpdateStatus($"Success! {amount} tokens claimed successfully!");

        // Record withdrawal in lifetime stats
        RecordWithdrawal(amount);

        // Deduct points from CreditSystem after successful claim
        DeductPointsAfterClaim(amount);

        // Clear input fields
        ClearInputFields();

        // Optional: Open website or show success screen
        StartCoroutine(OpenWebsiteAfterDelay(2f));
    }

    private IEnumerator HandleFailedClaim(
        UnityWebRequest request,
        string userTag,
        string walletAddress,
        int amount,
        int attempt)
    {
        string errorMessage = $"Request failed: {request.responseCode} - {request.error}";
        Debug.LogError($"Attempt {attempt}: {errorMessage}");

        if (request.downloadHandler != null && !string.IsNullOrEmpty(request.downloadHandler.text))
        {
            Debug.LogError($"Server response: {request.downloadHandler.text}");

            // Try to parse error response
            try
            {
                ErrorResponse errorResponse = JsonUtility.FromJson<ErrorResponse>(request.downloadHandler.text);
                if (errorResponse != null && !string.IsNullOrEmpty(errorResponse.message))
                {
                    errorMessage = errorResponse.message;

                    // Provide more specific error messages
                    if (errorResponse.message.Contains("execution reverted"))
                    {
                        errorMessage = "Blockchain transaction failed. This may be due to insufficient vault balance or network congestion.";
                    }
                    else if (errorResponse.message.Contains("vault"))
                    {
                        errorMessage = "Vault distribution failed. Please try again later.";
                    }
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"Could not parse error response: {e.Message}");
            }
        }

        UpdateStatus($"Error: {errorMessage}");

        // Retry logic
        if (attempt < maxRetryAttempts)
        {
            UpdateStatus($"Retrying in {retryDelay} seconds... (Attempt {attempt + 1}/{maxRetryAttempts})");
            yield return new WaitForSeconds(retryDelay);

            yield return StartCoroutine(SendClaimRequest(
                userTag,
                walletAddress,
                amount,
                attempt + 1
            ));
        }
        else
        {
            UpdateStatus($"Failed after {maxRetryAttempts} attempts. Please try again later.");
            Debug.LogError($"Max retry attempts reached. Withdrawal failed.");
        }
    }

    private void DeductPointsAfterClaim(int amount)
    {
        if (CreditSystem.Instance == null)
        {
            Debug.LogError("Cannot deduct points: CreditSystem not available");
            return;
        }

        // Deduct the specific withdrawal amount from CreditSystem
        CreditSystem.Instance.DeductPoints(
            amount,
            "Withdrawal",
            success =>
            {
                if (success)
                {
                    Debug.Log($"✓ Successfully deducted {amount} points from balance");
                }
                else
                {
                    Debug.LogError($"Failed to deduct {amount} points from balance");
                }
            }
        );
    }

    private void RecordWithdrawal(int amount)
    {
        int currentLifetimeWithdrawn = PlayerPrefs.GetInt(LIFETIME_WITHDRAWN_KEY, 0);
        int newLifetimeWithdrawn = currentLifetimeWithdrawn + amount;

        PlayerPrefs.SetInt(LIFETIME_WITHDRAWN_KEY, newLifetimeWithdrawn);
        PlayerPrefs.Save();

        Debug.Log($"Recorded withdrawal of {amount} points. Total lifetime withdrawn: {newLifetimeWithdrawn}");
    }

    private void ClearInputFields()
    {
        if (withdrawalAmountInputField != null)
        {
            withdrawalAmountInputField.text = string.Empty;
        }

        // Optionally clear wallet address
        // if (addressInputField != null)
        // {
        //     addressInputField.text = string.Empty;
        // }
    }

    private IEnumerator OpenWebsiteAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        Application.OpenURL("https://www.themagicworlds.com/");
    }
    #endregion

    #region UI Update
    private void UpdateStatus(string message)
    {
        if (tokenStatusText != null)
        {
            tokenStatusText.text = message;
        }
        Debug.Log($"Status: {message}");
    }
    #endregion

    #region Data Classes
    [System.Serializable]
    public class TokenDistributionRequest
    {
        public int vaultType;
        public string[] recipients;
        public string[] amounts; // Changed to string[] to handle large numbers
        public string tokenAddress;

        public TokenDistributionRequest(int vaultType, string[] recipients, string[] amounts, string tokenAddress)
        {
            this.vaultType = vaultType;
            this.recipients = recipients;
            this.amounts = amounts;
            this.tokenAddress = tokenAddress;
        }
    }

    [System.Serializable]
    public class ErrorResponse
    {
        public string message;
        public string error;
        public int statusCode;
    }
    #endregion
}