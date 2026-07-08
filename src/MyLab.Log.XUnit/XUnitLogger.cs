using System;
using System.IO;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Console;
using Microsoft.Extensions.Options;
using Xunit.Abstractions;

namespace MyLab.Log.XUnit
{
    /// <summary>
    /// Provides an implementation of <see cref="ILogger"/> that writes log messages to the xUnit test output.
    /// </summary>
    /// <remarks>
    /// This logger is designed to integrate with xUnit's <see cref="ITestOutputHelper"/> to capture log output
    /// during unit tests. It supports formatting log messages using a specified <see cref="ConsoleFormatter"/>.
    /// </remarks>
    public class XUnitLogger : ILogger
    {
        readonly string _categoryName;
        readonly ITestOutputHelper _xUnitOutput;
        readonly ConsoleFormatter _formatter;

        /// <summary>
        /// Gets or sets the <see cref="IExternalScopeProvider"/> used to manage and propagate logging scopes.
        /// </summary>
        /// <remarks>
        /// This property allows the logger to include contextual information from external scopes
        /// when formatting log messages. It is typically set by the logging infrastructure.
        /// </remarks>
        public IExternalScopeProvider ExternalScopeProvider { get; set; }

        /// <summary>
        /// Initializes a new instance of <see cref="XUnitLogger"/>
        /// </summary>
        public XUnitLogger(
            string categoryName,
            ITestOutputHelper xUnitOutput, 
            ConsoleFormatter formatter)
        {
            _categoryName = categoryName;
            _xUnitOutput = xUnitOutput;
            _formatter = formatter;
        }

        /// <summary>
        /// Initializes a new instance of <see cref="XUnitLogger"/>
        /// </summary>
        public XUnitLogger(
            string categoryName,
            ITestOutputHelper xUnitOutput)
        : this(categoryName, xUnitOutput, new SimpleConsoleFormatter())
        {
        }

        /// <inheritdoc />
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception exception, Func<TState, Exception, string> formatter)
        {
            LogEntry<TState> log = new LogEntry<TState>(logLevel, _categoryName, eventId, state, exception, formatter);

            var stringBuilder = new StringBuilder();
            using var textWriter = new StringWriter(stringBuilder);
            {
                _formatter.Write(log, ExternalScopeProvider, textWriter);
            }

            try
            {
                _xUnitOutput.WriteLine(stringBuilder.ToString());
            }
            catch
            {
                //Do nothing
            }
        }

        /// <inheritdoc />
        public bool IsEnabled(LogLevel logLevel)
        {
            return true;
        }

        /// <inheritdoc />
        public IDisposable BeginScope<TState>(TState state) where TState : notnull
        {
            return null;
        }

    }

    /// <summary>
    /// Provides an implementation of <see cref="ILogger"/> for a specific category type <typeparamref name="TCat"/>,
    /// writing log messages to the xUnit test output.
    /// </summary>
    /// <typeparam name="TCat">The category type for which logs are being written.</typeparam>
    /// <remarks>
    /// This logger is designed to integrate with xUnit's <see cref="ITestOutputHelper"/> to capture log output
    /// during unit tests. It supports formatting log messages using a specified <see cref="ConsoleFormatter"/>.
    /// </remarks>
    public class XUnitLogger<TCat> : XUnitLogger, ILogger<TCat>
    {
        /// <summary>
        /// Initializes a new instance of <see cref="XUnitLogger"/>
        /// </summary>
        public XUnitLogger(ITestOutputHelper xUnitOutput,
            ConsoleFormatter formatter)
        :base(typeof(TCat).Name, xUnitOutput, formatter)
        {
            
        }

        /// <summary>
        /// Initializes a new instance of <see cref="XUnitLogger"/>
        /// </summary>
        public XUnitLogger(ITestOutputHelper xUnitOutput)
            : base(typeof(TCat).Name, xUnitOutput, new SimpleConsoleFormatter())

        {

        }
    }
}