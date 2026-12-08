using System;

namespace Tegl.Optional.Unsafe
{
    /// <summary>
    /// Indicates a failed retrieval of a value from an empty optional.
    /// </summary>
    public class OptionValueMissingException : Exception
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="OptionValueMissingException"/> class.
        /// </summary>
        public OptionValueMissingException()
            : base()
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="OptionValueMissingException"/> class
        /// with a specified error message.
        /// </summary>
        /// <param name="message">The message that describes the error.</param>
        public OptionValueMissingException(string message)
            : base(message)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="OptionValueMissingException"/> class
        /// with a specified error message and the exception that caused it.
        /// </summary>
        /// <param name="message">The message that describes the error.</param>
        /// <param name="innerException">The exception that is the cause of the current exception.</param>
        public OptionValueMissingException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
