using System;
using System.IO;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Console;

namespace MyLab.Log.XUnit
{

    /// <summary>
    /// Provides a simple console formatter for logging, designed to format log messages
    /// in a straightforward and customizable manner.
    /// </summary>
    public class SimpleConsoleFormatter : ConsoleFormatter, IDisposable
    {
        /// <summary>
        /// Default formatter options
        /// </summary>
        public static SimpleConsoleFormatterOptions DefaultOptions = new SimpleConsoleFormatterOptions
        {
            SingleLine = false
        };

        readonly struct ConsoleColors
        {
            public ConsoleColor? Foreground { get; }

            public ConsoleColor? Background { get; }
            
            public ConsoleColors(ConsoleColor? foreground, ConsoleColor? background)
            {
                Foreground = foreground;
                Background = background;
            }
        }

        static readonly string MessagePadding = new string(' ', GetLogLevelString(LogLevel.Information).Length + ": ".Length);

        static readonly string NewLineWithMessagePadding = Environment.NewLine + MessagePadding;

        internal SimpleConsoleFormatterOptions FormatterOptions { get; set; }

        /// <summary>
        /// Initializes a new instance of <see cref="SimpleConsoleFormatter"/>
        /// </summary>
        public SimpleConsoleFormatter() : this(DefaultOptions) {}

        /// <summary>
        /// Initializes a new instance of <see cref="SimpleConsoleFormatter"/>
        /// </summary>
        public SimpleConsoleFormatter(SimpleConsoleFormatterOptions options)
            : base("simple")
        {
            FormatterOptions = options;
        }

        /// <inheritdoc />
        public void Dispose()
        {
        }

        /// <inheritdoc />
        public override void Write<TState>(in LogEntry<TState> logEntry, IExternalScopeProvider scopeProvider, TextWriter textWriter)
        {
            string text = logEntry.Formatter(logEntry.State, logEntry.Exception);
            if (logEntry.Exception != null || text != null)
            {
                LogLevel logLevel = logEntry.LogLevel;
                ConsoleColors logLevelConsoleColors = GetLogLevelConsoleColors(logLevel);
                string logLevelString = GetLogLevelString(logLevel);
                string text2 = null;
                string timestampFormat = FormatterOptions.TimestampFormat;
                if (timestampFormat != null)
                {
                    text2 = GetCurrentDateTime().ToString(timestampFormat);
                }
                if (text2 != null)
                {
                    textWriter.Write(text2);
                }
                if (logLevelString != null)
                {
                    WriteColoredMessage(textWriter, logLevelString, logLevelConsoleColors.Background, logLevelConsoleColors.Foreground);
                }
                CreateDefaultLogMessage(textWriter, in logEntry, text, scopeProvider);
            }
        }

        void CreateDefaultLogMessage<TState>(TextWriter textWriter, in LogEntry<TState> logEntry, string message, IExternalScopeProvider scopeProvider)
        {
            bool singleLine = FormatterOptions.SingleLine;
            int id = logEntry.EventId.Id;
            Exception exception = logEntry.Exception;
            textWriter.Write(": " + logEntry.Category + "[" + id + "]");
            if (!singleLine)
            {
                textWriter.Write(Environment.NewLine);
            }
            WriteScopeInformation(textWriter, scopeProvider, singleLine);
            WriteMessage(textWriter, message, singleLine);
            if (exception != null)
            {
                WriteMessage(textWriter, exception.ToString(), singleLine);
            }
            if (singleLine)
            {
                textWriter.Write(Environment.NewLine);
            }
        }

        void WriteMessage(TextWriter textWriter, string message, bool singleLine)
        {
            if (!string.IsNullOrEmpty(message))
            {
                if (singleLine)
                {
                    textWriter.Write(' ');
                    WriteReplacing(textWriter, Environment.NewLine, " ", message);
                }
                else
                {
                    textWriter.Write(MessagePadding);
                    WriteReplacing(textWriter, Environment.NewLine, NewLineWithMessagePadding, message);
                    textWriter.Write(Environment.NewLine);
                }
            }
            static void WriteReplacing(TextWriter writer, string oldValue, string newValue, string text)
            {
                string value = text.Replace(oldValue, newValue);
                writer.Write(value);
            }
        }

        DateTimeOffset GetCurrentDateTime()
        {
            if (!FormatterOptions.UseUtcTimestamp)
            {
                return DateTimeOffset.Now;
            }
            return DateTimeOffset.UtcNow;
        }

        static string GetLogLevelString(LogLevel logLevel)
        {
            return logLevel switch
            {
                LogLevel.Trace => "trce",
                LogLevel.Debug => "dbug",
                LogLevel.Information => "info",
                LogLevel.Warning => "warn",
                LogLevel.Error => "fail",
                LogLevel.Critical => "crit",
                _ => throw new ArgumentOutOfRangeException("logLevel"),
            };
        }

        ConsoleColors GetLogLevelConsoleColors(LogLevel logLevel)
        {
            if (FormatterOptions.ColorBehavior == LoggerColorBehavior.Disabled || (FormatterOptions.ColorBehavior == LoggerColorBehavior.Default && Console.IsOutputRedirected))
            {
                return new ConsoleColors(null, null);
            }
            return logLevel switch
            {
                LogLevel.Trace => new ConsoleColors(ConsoleColor.Gray, ConsoleColor.Black),
                LogLevel.Debug => new ConsoleColors(ConsoleColor.Gray, ConsoleColor.Black),
                LogLevel.Information => new ConsoleColors(ConsoleColor.DarkGreen, ConsoleColor.Black),
                LogLevel.Warning => new ConsoleColors(ConsoleColor.Yellow, ConsoleColor.Black),
                LogLevel.Error => new ConsoleColors(ConsoleColor.Black, ConsoleColor.DarkRed),
                LogLevel.Critical => new ConsoleColors(ConsoleColor.White, ConsoleColor.DarkRed),
                _ => new ConsoleColors(null, null),
            };
        }

        void WriteScopeInformation(TextWriter textWriter, IExternalScopeProvider scopeProvider, bool singleLine)
        {
            if (!FormatterOptions.IncludeScopes || scopeProvider == null)
            {
                return;
            }
            bool paddingNeeded = !singleLine;
            scopeProvider.ForEachScope(delegate (object scope, TextWriter state)
            {
                if (paddingNeeded)
                {
                    paddingNeeded = false;
                    state.Write(MessagePadding + "=> ");
                }
                else
                {
                    state.Write(" => ");
                }
                state.Write(scope);
            }, textWriter);
            if (!paddingNeeded && !singleLine)
            {
                textWriter.Write(Environment.NewLine);
            }
        }

        public static void WriteColoredMessage(TextWriter textWriter, string message, ConsoleColor? background, ConsoleColor? foreground)
        {
            if (background.HasValue)
            {
                textWriter.Write(GetBackgroundColorEscapeCode(background.Value));
            }
            if (foreground.HasValue)
            {
                textWriter.Write(GetForegroundColorEscapeCode(foreground.Value));
            }
            textWriter.Write(message);
            if (foreground.HasValue)
            {
                textWriter.Write("\u001b[39m\u001b[22m");
            }
            if (background.HasValue)
            {
                textWriter.Write("\u001b[49m");
            }
        }

        internal static string GetForegroundColorEscapeCode(ConsoleColor color)
        {
            return color switch
            {
                ConsoleColor.Black => "\u001b[30m",
                ConsoleColor.DarkRed => "\u001b[31m",
                ConsoleColor.DarkGreen => "\u001b[32m",
                ConsoleColor.DarkYellow => "\u001b[33m",
                ConsoleColor.DarkBlue => "\u001b[34m",
                ConsoleColor.DarkMagenta => "\u001b[35m",
                ConsoleColor.DarkCyan => "\u001b[36m",
                ConsoleColor.Gray => "\u001b[37m",
                ConsoleColor.Red => "\u001b[1m\u001b[31m",
                ConsoleColor.Green => "\u001b[1m\u001b[32m",
                ConsoleColor.Yellow => "\u001b[1m\u001b[33m",
                ConsoleColor.Blue => "\u001b[1m\u001b[34m",
                ConsoleColor.Magenta => "\u001b[1m\u001b[35m",
                ConsoleColor.Cyan => "\u001b[1m\u001b[36m",
                ConsoleColor.White => "\u001b[1m\u001b[37m",
                _ => "\u001b[39m\u001b[22m",
            };
        }

        internal static string GetBackgroundColorEscapeCode(ConsoleColor color)
        {
            return color switch
            {
                ConsoleColor.Black => "\u001b[40m",
                ConsoleColor.DarkRed => "\u001b[41m",
                ConsoleColor.DarkGreen => "\u001b[42m",
                ConsoleColor.DarkYellow => "\u001b[43m",
                ConsoleColor.DarkBlue => "\u001b[44m",
                ConsoleColor.DarkMagenta => "\u001b[45m",
                ConsoleColor.DarkCyan => "\u001b[46m",
                ConsoleColor.Gray => "\u001b[47m",
                _ => "\u001b[49m",
            };
        }
    }

}
