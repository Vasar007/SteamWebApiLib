using System;
using System.Runtime.Serialization;

namespace SteamWebApiLib.Exceptions
{
    /// <summary>
    /// Steam reported a failure or the response lacks data required for the request.
    /// </summary>
    [Serializable]
    public class SteamApiBadRequestException : Exception
    {
        /// <summary>
        /// Creates the exception.
        /// </summary>
        public SteamApiBadRequestException()
        {
        }

        /// <summary>
        /// Describes the response error.
        /// </summary>
        /// <param name="message">Exception description.</param>
        public SteamApiBadRequestException(string message)
          : base(message)
        {
        }

        /// <summary>
        /// Describes the response error and preserves the cause.
        /// </summary>
        /// <param name="message">Exception description.</param>
        /// <param name="innerException">The original exception.</param>
        public SteamApiBadRequestException(string message, Exception innerException)
          : base(message, innerException)
        {
        }

        /// <summary>
        /// Creates the exception from serialized data.
        /// </summary>
        /// <param name="info">Serialization info.</param>
        /// <param name="context">Serialization context.</param>
        [Obsolete("Formatter-based serialization is obsolete.", DiagnosticId = "SYSLIB0051")]
        protected SteamApiBadRequestException(SerializationInfo info, StreamingContext context)
          : base(info, context)
        {
        }
    }
}
