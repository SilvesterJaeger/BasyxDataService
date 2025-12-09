using Microsoft.AspNetCore.Mvc.Formatters;
using System.Text;

namespace BasyxDataService.Services
{
    /// <summary>
    /// A custom <see cref="TextInputFormatter"/> that reads the request body
    /// as a raw string for several text-based media types (e.g. Flux queries).
    /// </summary>
    public class PlainTextInputFormatter : TextInputFormatter
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="PlainTextInputFormatter"/> class
        /// and registers supported media types and encodings.
        /// </summary>
        public PlainTextInputFormatter()
        {
            // Supported media types
            SupportedMediaTypes.Add("text/plain");
            SupportedMediaTypes.Add("application/json");
            SupportedMediaTypes.Add("application/vnd.flux");

            // Supported text encodings
            SupportedEncodings.Add(Encoding.UTF8);
            SupportedEncodings.Add(Encoding.Unicode);
        }

        /// <summary>
        /// Determines whether this formatter can read the specified type.
        /// </summary>
        /// <param name="type">The target type to be read from the request body.</param>
        /// <returns>
        /// <c>true</c> if the type is <see cref="string"/>; otherwise <c>false</c>.
        /// </returns>
        protected override bool CanReadType(Type type)
        {
            return type == typeof(string);
        }

        /// <summary>
        /// Reads the request body as a string using the specified encoding.
        /// </summary>
        /// <param name="context">
        /// The <see cref="InputFormatterContext"/> that provides the HTTP context
        /// and model metadata.
        /// </param>
        /// <param name="encoding">The encoding to use when reading the body.</param>
        /// <returns>
        /// An <see cref="InputFormatterResult"/> that contains the raw request body
        /// as a string.
        /// </returns>
        public override async Task<InputFormatterResult> ReadRequestBodyAsync(
            InputFormatterContext context,
            Encoding encoding)
        {
            using var reader = new StreamReader(context.HttpContext.Request.Body, encoding);
            var content = await reader.ReadToEndAsync();
            return await InputFormatterResult.SuccessAsync(content);
        }
    }
}
