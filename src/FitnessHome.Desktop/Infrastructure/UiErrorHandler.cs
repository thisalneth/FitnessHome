using System;
using System.Threading.Tasks;
using System.Windows.Forms;
using FitnessHome.Core.Exceptions;
using fitness_home.Views.Messages;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;

namespace fitness_home.Infrastructure
{
    public interface IUiErrorHandler
    {
        void ShowError(Exception exception, string contextMessage, bool exitOnClose = false);
        Task ExecuteSafeAsync(Func<Task> action, string contextMessage, Control busyControl = null, bool exitOnError = false);
    }

    internal sealed class UiErrorHandler : IUiErrorHandler
    {
        private readonly ILogger<UiErrorHandler> _logger;

        public UiErrorHandler(ILogger<UiErrorHandler> logger)
        {
            _logger = logger;
        }

        public void ShowError(Exception exception, string contextMessage, bool exitOnClose = false)
        {
            _logger.LogError(exception, "UI operation failed: {Context}", contextMessage);

            Form activeOwner = Form.ActiveForm;
            if (activeOwner != null && !activeOwner.IsDisposed && activeOwner.InvokeRequired)
            {
                activeOwner.BeginInvoke(new Action(() => ShowErrorDialog(exception, exitOnClose, activeOwner)));
                return;
            }

            ShowErrorDialog(exception, exitOnClose, activeOwner);
        }

        private static void ShowErrorDialog(Exception exception, bool exitOnClose, Form owner)
        {
            ErrorType errorType = exception is DatabaseUnavailableException or SqlException
                ? ErrorType.DatabaseError
                : ErrorType.UnexpectedError;

            string title = exception is ValidationException or DuplicateRegistrationException or EntityNotFoundException
                ? "Please check your input"
                : errorType == ErrorType.DatabaseError
                    ? "Unable to connect to the database"
                    : "An unexpected error has occurred";

            string detail = exception is ConcurrencyConflictException or ValidationException or DuplicateRegistrationException or EntityNotFoundException
                ? exception.Message
                : errorType == ErrorType.DatabaseError
                    ? "Please verify SQL Server Express is running and try again."
                    : "Please try again or inspect application logs for details.";

            using ApplicationError dialog = new(errorType, title, detail, exitOnClose);
            if (owner != null && !owner.IsDisposed && owner.Visible)
            {
                dialog.ShowDialog(owner);
            }
            else
            {
                dialog.ShowDialog();
            }
        }

        public async Task ExecuteSafeAsync(
            Func<Task> action,
            string contextMessage,
            Control busyControl = null,
            bool exitOnError = false)
        {
            if (busyControl != null && !busyControl.IsDisposed)
            {
                busyControl.Enabled = false;
            }

            try
            {
                await action();
            }
            catch (OperationCanceledException)
            {
                // Ignore expected cancellations on close/navigation.
            }
            catch (Exception ex)
            {
                ShowError(ex, contextMessage, exitOnError);
            }
            finally
            {
                if (busyControl != null && !busyControl.IsDisposed)
                {
                    busyControl.Enabled = true;
                }
            }
        }
    }
}
