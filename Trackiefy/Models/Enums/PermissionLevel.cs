namespace Trackiefy.Models.Enums
{
    /// <summary>
    /// Granularity of access granted on an individual asset.
    /// View = read-only visibility.
    /// Checkout = can check the asset in/out.
    /// Manage = full control (admin-delegated).
    /// </summary>
    public enum PermissionLevel
    {
        View,
        Checkout,
        Manage
    }
}
