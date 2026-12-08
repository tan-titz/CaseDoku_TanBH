namespace CaseDoku.Game
{
    // Store settings that ship with the build. The licensing key is public (it only checks signatures), so it is safe
    // in source control.
    public static class StoreConfig
    {
        // Play Console > Monetize with Play > Monetization setup > Licensing: "Base64-encoded RSA public key".
        // Empty: Google Play receipts are not validated (a warning is logged on Android).
        public const string GooglePlayPublicKey = "";
    }
}
