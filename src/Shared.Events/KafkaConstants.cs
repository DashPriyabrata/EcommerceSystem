namespace Shared.Events
{
    /// <summary>
    /// Kafka topic and configuration constants
    /// </summary>
    public static class KafkaConstants
    {
        /// <summary>Topic name for order creation events</summary>
        public const string OrderCreatedTopic = "order-created";

        /// <summary>Topic name for user creation events</summary>
        public const string UserCreatedTopic = "user-created";
    }
}
