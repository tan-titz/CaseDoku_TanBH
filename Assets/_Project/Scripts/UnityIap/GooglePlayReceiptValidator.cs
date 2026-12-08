using System;
using UnityEngine;
using UnityEngine.Purchasing.Security;

namespace CaseDoku.UnityIap
{
    // On-device Google Play receipt check: the purchase must be signed by the app's Play licensing key and belong to
    // this package, which stops fake receipts from patched billing clients. Runs on Android devices only; elsewhere
    // everything passes.
    internal sealed class GooglePlayReceiptValidator
    {
        private readonly CrossPlatformValidator _validator;

        public GooglePlayReceiptValidator(string publicKey)
        {
            if (Application.platform != RuntimePlatform.Android) return;
            string key = publicKey?.Trim();
            if (string.IsNullOrEmpty(key))
            {
                Debug.LogWarning("[CaseDoku] No Google Play licensing key (StoreConfig): purchases are NOT validated.");
                return;
            }
            try
            {
                _validator = new CrossPlatformValidator(Convert.FromBase64String(key), Application.identifier);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[CaseDoku] Invalid Google Play licensing key; purchases are NOT validated. " + e.Message);
            }
        }

        // True when the receipt is genuine and holds productId as purchased.
        public bool IsValid(string receipt, string productId, out string error)
        {
            error = null;
            if (_validator == null) return true;
            if (string.IsNullOrEmpty(receipt))
            {
                error = "empty receipt";
                return false;
            }
            try
            {
                foreach (IPurchaseReceipt r in _validator.Validate(receipt))
                    if (r is GooglePlayReceipt g && g.productID == productId && g.purchaseState == GooglePurchaseState.Purchased)
                        return true;
                error = "receipt does not hold " + productId;
                return false;
            }
            catch (Exception e)
            {
                error = e.Message;
                return false;
            }
        }
    }
}
