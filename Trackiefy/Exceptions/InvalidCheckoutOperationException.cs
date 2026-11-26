namespace Trackiefy.Exceptions
{
    /// <summary>
    /// Thrown when a checkout or return operation violates business rules
    /// (e.g. returning an asset that was never checked out, double-return).
    /// </summary>
    public class InvalidCheckoutOperationException : Exception
    {
        public int CheckoutId { get; }

        public InvalidCheckoutOperationException(int checkoutId)
            : base($"Invalid operation on checkout record {checkoutId}.")
        {
            CheckoutId = checkoutId;
        }

        public InvalidCheckoutOperationException(int checkoutId, string message)
            : base(message)
        {
            CheckoutId = checkoutId;
        }

        public InvalidCheckoutOperationException(int checkoutId, string message, Exception innerException)
            : base(message, innerException)
        {
            CheckoutId = checkoutId;
        }
    }
}
