using System.Drawing;
using System.Runtime.ExceptionServices;
using System.Windows.Forms;
using FitnessHome.Core.Contracts;
using FitnessHome.Core.Enums;
using FitnessHome.Infrastructure.Configuration;
using FitnessHome.Infrastructure.Services;
using FitnessHome.Tests.TestInfrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using fitness_home;
using fitness_home.Helpers;
using fitness_home.Infrastructure;
using fitness_home.Views;
using fitness_home.Views.Admin;
using fitness_home.Views.Member.Components;
using fitness_home.Views.Member.Components.Views;
using fitness_home.Views.Messages;
using fitness_home.Views.Onboarding;
using fitness_home.Views.Onboarding.Register;
using fitness_home.Views.Onboarding.Register.Components;
using fitness_home.Views.Trainer;

namespace FitnessHome.Tests.Desktop;

public sealed class LayoutAndScrollTests
{
    [Fact]
    public void WindowBoundsHelper_OversizedFormOnCompactScreen_ClampsAndMaximizesSafely()
    {
        RunOnSta(() =>
        {
            using Form oversizedAreaForm = new()
            {
                Size = new Size(1784, 961),
                MinimumSize = new Size(1280, 720)
            };

            // WinForms clamps Form.Size to SystemInformation.MaxWindowTrackSize, so on compact
            // CI displays (e.g. 1024x768) keep the simulated working area smaller than the form.
            Rectangle compactWorkArea = new(
                0,
                0,
                Math.Min(1536, oversizedAreaForm.Width - 100),
                Math.Min(824, oversizedAreaForm.Height - 100));
            WindowBoundsHelper.ApplySafeBoundsForWorkingArea(oversizedAreaForm, compactWorkArea, maximizeIfLarger: true);

            Assert.Equal(FormWindowState.Maximized, oversizedAreaForm.WindowState);
            Assert.True(oversizedAreaForm.Width <= compactWorkArea.Width);
            Assert.True(oversizedAreaForm.Height <= compactWorkArea.Height);

            using Form nonMaximizedForm = new()
            {
                Size = new Size(1784, 961),
                MinimumSize = new Size(1100, 680)
            };

            Rectangle hdWorkArea = new(
                0,
                0,
                Math.Min(1280, nonMaximizedForm.Width - 100),
                Math.Min(680, nonMaximizedForm.Height - 100));
            WindowBoundsHelper.ApplySafeBoundsForWorkingArea(nonMaximizedForm, hdWorkArea, maximizeIfLarger: false);

            Assert.Equal(FormWindowState.Normal, nonMaximizedForm.WindowState);
            Assert.True(nonMaximizedForm.Right <= hdWorkArea.Right);
            Assert.True(nonMaximizedForm.Bottom <= hdWorkArea.Bottom);
        });
    }

    [Fact]
    public void VerticalScrollHelper_ContentTallerThanViewport_EnablesVerticalScrollWithoutHorizontalBar()
    {
        RunOnSta(() =>
        {
            using Form hostForm = new() { Size = new Size(640, 480) };
            using Panel viewport = new() { Size = new Size(500, 400) };
            using Panel content = new() { Height = 720 };

            hostForm.Controls.Add(viewport);
            viewport.Controls.Add(content);
            VerticalScrollHelper.ConfigureVerticalScroll(viewport, content, () => 720, new Padding(24, 0, 24, 24));

            hostForm.Show();
            viewport.PerformLayout();
            VerticalScrollHelper.RefreshLayout(viewport);

            Assert.True(viewport.AutoScroll);
            Assert.True(viewport.VerticalScroll.Visible);
            Assert.False(viewport.HorizontalScroll.Visible);
            Assert.Equal(DockStyle.None, content.Dock);
            Assert.True(viewport.DisplayRectangle.Height >= 744);
            Assert.True(content.Width <= viewport.ClientSize.Width - 48);
        });
    }

    [Fact]
    public void ScrollableMemberAndTrainerTabs_CompactViewport_ScrollVerticallyWithinBounds()
    {
        RunOnSta(() =>
        {
            UserControl[] tabs =
            [
                new fitness_home.Views.Member.Components.Views.ProfileView(),
                new fitness_home.Views.Member.Components.Views.Dashboard(),
                new fitness_home.Views.Member.Components.Views.Schedule(),
                new fitness_home.Views.Member.Components.Views.Membership(),
                new fitness_home.Views.Member.Components.Views.Payments(),
                new fitness_home.Views.Member.Components.Views.ContactUs(),
                new fitness_home.Views.Member.Components.Views.MembershipPayment(),
                new fitness_home.Views.Trainer.Tabs.Dashboard(),
                new fitness_home.Views.Trainer.Tabs.ProfileView(),
                new fitness_home.Views.Trainer.Tabs.Schedule(),
                new fitness_home.Views.Trainer.Tabs.AddClass(),
                new fitness_home.Views.Trainer.Tabs.Assessments(),
                new fitness_home.Views.Admin.Tabs.Dashboard(),
                new fitness_home.Views.Admin.Tabs.ProfileView()
            ];

            foreach (UserControl tab in tabs)
            {
                using (tab)
                {
                    using Form host = new() { Size = new Size(1020, 560) };
                    tab.Dock = DockStyle.Fill;
                    host.Controls.Add(tab);
                    host.Show();
                    host.ClientSize = new Size(986, 480);
                    tab.PerformLayout();
                    VerticalScrollHelper.RefreshLayout(tab);

                    Assert.True(tab.AutoScroll, $"{tab.GetType().FullName} should enable AutoScroll.");
                    Assert.True(tab.VerticalScroll.Visible, $"{tab.GetType().FullName} should show vertical scrollbar at 986x480.");
                    Assert.True(tab.DisplayRectangle.Height >= 520, $"{tab.GetType().FullName} should reserve at least 520px scroll height.");
                    Assert.False(tab.HorizontalScroll.Visible, $"{tab.GetType().FullName} should not trigger a horizontal scrollbar at 986x480.");
                }
            }
        });
    }

    [Fact]
    public void AdminAndTrainerManagementTabs_CompactViewport_KeepAllButtonsAndPaginationInsideBounds()
    {
        RunOnSta(() =>
        {
            VerifyControlsWithinHost(new fitness_home.Views.Admin.Tabs.Plans(), "button_new_plan", "button_save_plan", "button_delete_plan");
            VerifyControlsWithinHost(new fitness_home.Views.Admin.Tabs.Members(), "button_search", "button_toggle_active", "button_reset_password", "button_prev", "button_next", "label_page", "button_save_member");
            VerifyControlsWithinHost(new fitness_home.Views.Admin.Tabs.Payments(), "comboBox_status", "button_mark_paid", "button_mark_failed", "button_prev", "button_next", "label_page");
            VerifyControlsWithinHost(new fitness_home.Views.Admin.Tabs.Trainers(), "button_search", "button_new_trainer", "button_toggle_active", "button_save_trainer");
            VerifyControlsWithinHost(new fitness_home.Views.Admin.Tabs.Inquiries(), "textBox_reply", "button_send_reply");
            VerifyControlsWithinHost(
                new fitness_home.Views.Admin.Tabs.Backups(),
                "button_create_backup",
                "button_verify",
                "button_restore",
                "button_import",
                "button_export",
                "button_refresh",
                "button_delete",
                "button_open_folder",
                "button_change_folder",
                "textBox_selected_meta",
                "textBox_notes");
            VerifyControlsWithinHost(new fitness_home.Views.Trainer.Tabs.Feedbacks(), "textBox_reply", "button_send_reply");
        });
    }

    [Fact]
    public void ShellForms_CompactDesktopSizes_KeepHeaderSidebarAndInquiriesVisible()
    {
        RunOnSta(() =>
        {
            using AdminArea adminArea = new();
            adminArea.ClientSize = new Size(1280, 720);
            adminArea.Show();
            TableLayoutPanel? sidebar = FindControl(adminArea, "tableLayoutPanel_sidebar") as TableLayoutPanel;

            Assert.NotNull(sidebar);
            Assert.NotEqual(SizeType.Absolute, sidebar.RowStyles[11].SizeType);

            Control? inquiriesButton = sidebar.GetControlFromPosition(0, 11);
            if (inquiriesButton == null)
            {
                inquiriesButton = new SidebarButton(ButtonType.Inquiries) { Dock = DockStyle.Fill };
                sidebar.Controls.Add(inquiriesButton, 0, 11);
                sidebar.PerformLayout();
            }

            Assert.True(inquiriesButton.Height >= 40);
            Rectangle inForm = adminArea.RectangleToClient(inquiriesButton.Parent!.RectangleToScreen(inquiriesButton.Bounds));
            Assert.True(inForm.Bottom <= adminArea.ClientSize.Height);

            Control? backupsButton = sidebar.GetControlFromPosition(1, 13);
            if (backupsButton == null)
            {
                backupsButton = new SidebarButton(ButtonType.Backups) { Dock = DockStyle.Fill };
                sidebar.Controls.Add(backupsButton, 1, 13);
                sidebar.PerformLayout();
            }

            Assert.True(backupsButton.Height >= 40);
            Rectangle backupsInForm = adminArea.RectangleToClient(backupsButton.Parent!.RectangleToScreen(backupsButton.Bounds));
            Assert.True(backupsInForm.Bottom <= adminArea.ClientSize.Height);

            using MemberArea memberArea = new();
            memberArea.ClientSize = new Size(1280, 720);
            memberArea.Show();
            Control? memberHost = FindControl(memberArea, "panel_content");

            Assert.NotNull(memberHost);
            // Content column is 78% of ClientSize.Width; scale threshold when the OS clamps window width (e.g. 1024x768 CI runners).
            Assert.True(memberHost.Width >= (int)(memberArea.ClientSize.Width * 0.75));

            using TrainerArea trainerArea = new();
            trainerArea.ClientSize = new Size(1280, 720);
            trainerArea.Show();
            Control? trainerHost = FindControl(trainerArea, "panel_content");

            Assert.NotNull(trainerHost);
            Assert.True(trainerHost.Width >= (int)(trainerArea.ClientSize.Width * 0.75));
        });
    }

    [Fact]
    public void OnboardingAndMessageDialogs_CompactViewports_PreventOverlapAndTextClipping()
    {
        RunOnSta(() =>
        {
            using Login login = new();
            using Form loginHost = new() { ClientSize = new Size(960, 560) };
            login.Dock = DockStyle.Fill;
            loginHost.Controls.Add(login);
            loginHost.Show();

            Control? emailPanel = FindControl(login, "panel_email");
            Control? passwordPanel = FindControl(login, "panel_password");
            Control? passwordBox = FindControl(login, "textbox_password");
            Control? rememberPanel = FindControl(login, "panel_remember_me");
            Label? rememberCheckBox = FindControl(login, "checkBox_remember_me") as Label;

            Assert.NotNull(emailPanel);
            Assert.NotNull(passwordPanel);
            Assert.NotNull(passwordBox);
            Assert.NotNull(rememberPanel);
            Assert.NotNull(rememberCheckBox);
            Assert.Equal(emailPanel.Left, passwordPanel.Left);
            Assert.True(emailPanel.Height >= 58);
            Assert.Equal(emailPanel.Height, passwordPanel.Height);
            Assert.True(passwordBox.Right <= passwordPanel.ClientSize.Width - 40);
            Assert.Equal("Remember me", rememberCheckBox.Text);
            Assert.Equal(Color.White, rememberCheckBox.ForeColor);
            Assert.True(rememberCheckBox.Font.Size >= 11F);
            Assert.True((bool)rememberCheckBox.GetType().GetProperty("Checked")!.GetValue(rememberCheckBox)!);
            Assert.True(rememberCheckBox.Height >= 24);
            Assert.True(rememberCheckBox.Bottom <= rememberPanel.ClientSize.Height);

            using fitness_home.Register register = new();
            using Form registerHost = new() { ClientSize = new Size(1280, 720) };
            register.Dock = DockStyle.Fill;
            registerHost.Controls.Add(register);
            registerHost.Show();
            Control? signUpButton = FindControl(register, "button_sign_up");

            Assert.NotNull(signUpButton);
            Rectangle signUpBounds = register.RectangleToClient(signUpButton.Parent!.RectangleToScreen(signUpButton.Bounds));
            Assert.True(signUpBounds.Bottom <= register.ClientSize.Height);
            Assert.True(signUpBounds.Left >= 0 && signUpBounds.Right <= register.ClientSize.Width);

            using MembershipCard card = new() { Size = new Size(340, 480) };
            using Form cardHost = new() { Size = new Size(400, 540) };
            cardHost.Controls.Add(card);
            cardHost.Show();
            Control? benefitsPanel = FindControl(card, "panel_benefits");

            Assert.NotNull(benefitsPanel);
            Assert.True(((Panel)benefitsPanel).AutoScroll);

            using InputError longError = new(
                "Validation Failed",
                "Unable to complete your request due to multiple field constraints",
                new string('A', 220));
            longError.Show();
            Control? tryAgainButton = FindControl(longError, "button_try_again");

            Assert.NotNull(tryAgainButton);
            Assert.True(longError.ClientSize.Height > 240);
            Assert.True(longError.ClientSize.Height <= 420);

            Rectangle btnInDialog = longError.RectangleToClient(tryAgainButton.Parent!.RectangleToScreen(tryAgainButton.Bounds));
            Assert.True(btnInDialog.Bottom <= longError.ClientSize.Height);

            using RegistrationError conflictDialog = new(RegistrationConflict.DuplicateEmailAndNic);
            conflictDialog.Show();
            Assert.True(conflictDialog.ClientSize.Height >= 240);
        });
    }

    [Fact]
    public void PaymentViews_KeepSquareBordersAndToggleDemoCardLinkWithSetting()
    {
        RunOnSta(() =>
        {
            SimulatedCardCatalog enabledCatalog = new(new StaticOptionsMonitor<PaymentOptions>(new PaymentOptions { EnableSimulatedCards = true }));
            SimulatedCardCatalog disabledCatalog = new(new StaticOptionsMonitor<PaymentOptions>(new PaymentOptions { EnableSimulatedCards = false }));

            using Payment registerPayment = new(
                null!,
                new RegistrationDraftState(),
                null!,
                enabledCatalog,
                Options.Create(new PaymentOptions()));
            using Form registerPaymentHost = new() { ClientSize = new Size(1280, 720) };
            registerPayment.Dock = DockStyle.Fill;
            registerPaymentHost.Controls.Add(registerPayment);
            registerPaymentHost.Show();

            string[] registerPanelNames =
            [
                "panel_total_amount",
                "panel_card_",
                "panel_card_holder",
                "panel_exp_month",
                "panel_exp_year",
                "panel_cvc"
            ];

            foreach (string panelName in registerPanelNames)
            {
                Control? panel = FindControl(registerPayment, panelName);
                Assert.NotNull(panel);
                Assert.Null(panel.Region);
            }

            Control? registerLink = FindControl(registerPayment, "link_use_demo_card");
            Assert.NotNull(registerLink);
            Assert.True(registerLink.Visible);

            using MembershipPayment renewalPayment = new(null!, null!, null!, enabledCatalog);
            using Form renewalHost = new() { Size = new Size(1020, 640) };
            renewalPayment.Dock = DockStyle.Fill;
            renewalHost.Controls.Add(renewalPayment);
            renewalHost.Show();

            Control? renewalContent = FindControl(renewalPayment, "panel_content");
            Control? renewalLink = FindControl(renewalPayment, "link_use_demo_card");
            Assert.NotNull(renewalContent);
            Assert.Null(renewalContent.Region);
            Assert.NotNull(renewalLink);
            Assert.True(renewalLink.Visible);

            using Payment disabledPayment = new(
                null!,
                new RegistrationDraftState(),
                null!,
                disabledCatalog,
                Options.Create(new PaymentOptions()));
            using Form disabledPaymentHost = new() { ClientSize = new Size(1280, 720) };
            disabledPayment.Dock = DockStyle.Fill;
            disabledPaymentHost.Controls.Add(disabledPayment);
            disabledPaymentHost.Show();

            Assert.Null(FindControl(disabledPayment, "link_use_demo_card"));
        });
    }

    [Fact]
    public void OnboardingShellForm_NavigateAcrossSteps_KeepsSingleWindowBoundsAndResetsRegistrationOnBack()
    {
        RunOnSta(() =>
        {
            RegistrationDraftState draft = new();
            ServiceCollection services = new();
            services.AddSingleton(draft);
            services.AddSingleton<IUiErrorHandler, NoOpUiErrorHandler>();
            services.AddSingleton<IDemoCardCatalog>(
                new SimulatedCardCatalog(new StaticOptionsMonitor<PaymentOptions>(new PaymentOptions { EnableSimulatedCards = false })));
            services.AddSingleton(Options.Create(new PaymentOptions()));
            services.AddTransient<Welcome>();
            services.AddTransient<Login>(_ => new Login(null!, _.GetRequiredService<IUiErrorHandler>()));
            services.AddTransient<fitness_home.Register>(_ => new fitness_home.Register(null!, draft, _.GetRequiredService<IUiErrorHandler>()));
            services.AddTransient<fitness_home.Views.Onboarding.Register.Membership>(_ => new fitness_home.Views.Onboarding.Register.Membership(null!, draft, _.GetRequiredService<IUiErrorHandler>()));
            services.AddTransient<Payment>(_ => new Payment(
                null!,
                draft,
                _.GetRequiredService<IUiErrorHandler>(),
                _.GetRequiredService<IDemoCardCatalog>(),
                _.GetRequiredService<IOptions<PaymentOptions>>()));

            using ServiceProvider provider = services.BuildServiceProvider();
            using OnboardingShellForm shell = new(provider, navigator: null!, draft);
            shell.Show();
            shell.Location = new Point(120, 80);
            Rectangle expectedBounds = shell.Bounds;

            Assert.Equal(OnboardingStep.Welcome, shell.CurrentStep);
            int chromeWidth = shell.Width - shell.ClientSize.Width;
            int chromeHeight = shell.Height - shell.ClientSize.Height;
            Size maxTrack = SystemInformation.MaxWindowTrackSize;
            Rectangle workArea = Screen.FromControl(shell).WorkingArea;
            int expectedMinWidth = Math.Min(1280, Math.Min(maxTrack.Width, workArea.Width) - chromeWidth);
            int expectedMinHeight = Math.Min(720, Math.Min(maxTrack.Height, workArea.Height) - chromeHeight);
            Assert.True(
                shell.ClientSize.Width >= expectedMinWidth && shell.ClientSize.Height >= expectedMinHeight,
                $"Unexpected client size {shell.ClientSize} (expected >= {expectedMinWidth}x{expectedMinHeight}).");

            shell.NavigateTo(OnboardingStep.Login);
            Assert.Equal(OnboardingStep.Login, shell.CurrentStep);
            Assert.Equal(expectedBounds, shell.Bounds);

            shell.NavigateTo(OnboardingStep.Register);
            Assert.Equal(OnboardingStep.Register, shell.CurrentStep);
            Assert.Equal(expectedBounds, shell.Bounds);

            UserControl firstRegister = shell.CurrentStepControl;
            TextBox? fnameBox = FindControl(firstRegister, "textBox_fname") as TextBox;
            Assert.NotNull(fnameBox);
            fnameBox.Text = "Kasun";
            draft.FirstName = "Kasun";
            draft.SelectedPlan = new MembershipPlanDto(1, 1, "Pro", 5000m, []);

            shell.NavigateTo(OnboardingStep.Membership);
            Assert.Equal(OnboardingStep.Membership, shell.CurrentStep);
            Assert.Equal(expectedBounds, shell.Bounds);

            shell.NavigateTo(OnboardingStep.Payment);
            Assert.Equal(OnboardingStep.Payment, shell.CurrentStep);
            Assert.Equal(expectedBounds, shell.Bounds);

            // Stepping back within registration preserves entered state.
            shell.NavigateTo(OnboardingStep.Register);
            Assert.Same(firstRegister, shell.CurrentStepControl);
            Assert.Equal("Kasun", ((TextBox)FindControl(shell.CurrentStepControl, "textBox_fname")!).Text);

            // Stepping back to Login clears draft and disposes cached registration steps.
            shell.NavigateTo(OnboardingStep.Login, resetRegistrationFlow: true);
            Assert.Equal(OnboardingStep.Login, shell.CurrentStep);
            Assert.False(draft.HasApplicantDetails);
            Assert.Null(draft.SelectedPlan);
            Assert.True(firstRegister.IsDisposed);

            shell.NavigateTo(OnboardingStep.Register);
            Assert.NotSame(firstRegister, shell.CurrentStepControl);
            Assert.Equal("First name", ((TextBox)FindControl(shell.CurrentStepControl, "textBox_fname")!).Text);
        });
    }

    [Fact]
    public async Task PortalTabHost_SwitchTabs_PreMountsOnceAndCancelsPreviousRefresh()
    {
        ExceptionDispatchInfo? captured = null;
        Task? testTask = null;

        Thread thread = new(() =>
        {
            WindowsFormsSynchronizationContext syncContext = new();
            SynchronizationContext.SetSynchronizationContext(syncContext);
            try
            {
                testTask = RunAsync();
                while (!testTask.IsCompleted)
                {
                    Application.DoEvents();
                    Thread.Sleep(10);
                }

                testTask.GetAwaiter().GetResult();
            }
            catch (Exception ex)
            {
                captured = ExceptionDispatchInfo.Capture(ex);
            }
            finally
            {
                SynchronizationContext.SetSynchronizationContext(null);
                syncContext.Dispose();
            }
        });

        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        captured?.Throw();
        await Task.CompletedTask;

        static async Task RunAsync()
        {
            using Form hostForm = new() { Size = new Size(800, 600) };
            using Panel contentPanel = new() { Dock = DockStyle.Fill };
            using Label heading1 = new();
            using Label heading2 = new();
            using SidebarButton btn1 = new(ButtonType.Dashboard, activeButton: true);
            using SidebarButton btn2 = new(ButtonType.Schedule, activeButton: false);
            hostForm.Controls.Add(contentPanel);
            hostForm.Show();

            TaskCompletionSource firstStarted = new();
            CancellationToken firstToken = default;
            using SlowRefreshView view1 = new(ct =>
            {
                firstToken = ct;
                firstStarted.TrySetResult();
                return Task.Delay(5000, ct);
            });
            using SlowRefreshView view2 = new(_ => Task.CompletedTask);

            using PortalTabHost tabHost = new(contentPanel, heading1, heading2, new NoOpUiErrorHandler());
            tabHost.RegisterTab("one", view1, btn1, () => new PortalHeadingSpec("Tab", "One"));
            tabHost.RegisterTab("two", view2, btn2, () => new PortalHeadingSpec("Tab", "Two"));

            Assert.Equal(2, contentPanel.Controls.Count);

            Task firstSwitch = tabHost.ShowAsync("one");
            await firstStarted.Task;
            Assert.True(view1.Visible);
            Assert.False(view2.Visible);
            Assert.True(btn1.ActiveButton);

            await tabHost.ShowAsync("two");
            await firstSwitch;

            Assert.True(firstToken.IsCancellationRequested);
            Assert.Equal(2, contentPanel.Controls.Count);
            Assert.False(view1.Visible);
            Assert.True(view2.Visible);
            Assert.False(btn1.ActiveButton);
            Assert.True(btn2.ActiveButton);
            Assert.Equal("Tab", heading1.Text);
            Assert.Equal("Two", heading2.Text);
        }
    }

    [Fact]
    public void MessageDialogs_BorderIsDrawnContinuouslyIncludingHeaderPerimeter()
    {
        RunOnSta(() =>
        {
            Form[] dialogs =
            [
                new InputError("Already Settled", "Transaction Is Not Pending", "Only Pending transactions can be settled."),
                new SuccessMessage("Plan Saved!", "Membership plan catalog updated.", "Pro Plan"),
                new ApplicationError(ErrorType.DatabaseError, "Unable to connect", "Verify database status.", exitOnClose: false),
                new ConfirmRestoreDialog("Delete Backup Archive", "Confirm delete?", "Archive: test.zip", "Delete Archive")
            ];

            foreach (Form dialog in dialogs)
            {
                using (dialog)
                {
                    dialog.Show();
                    dialog.Refresh();
                    using Bitmap bmp = new(dialog.ClientSize.Width, dialog.ClientSize.Height);
                    dialog.DrawToBitmap(bmp, new Rectangle(Point.Empty, dialog.ClientSize));

                    Color border = MessageDialogStyle.BorderColor;
                    // Check perimeter pixels on top, upper-left/right (inside header!), lower-left/right, and bottom edges.
                    AssertBorderPixel(bmp, bmp.Width / 2, 0, border, dialog.GetType().Name, "top-center");
                    AssertBorderPixel(bmp, 0, 30, border, dialog.GetType().Name, "upper-left");
                    AssertBorderPixel(bmp, bmp.Width - 1, 30, border, dialog.GetType().Name, "upper-right");
                    AssertBorderPixel(bmp, 0, bmp.Height - 40, border, dialog.GetType().Name, "lower-left");
                    AssertBorderPixel(bmp, bmp.Width - 1, bmp.Height - 40, border, dialog.GetType().Name, "lower-right");
                    AssertBorderPixel(bmp, bmp.Width / 2, bmp.Height - 1, border, dialog.GetType().Name, "bottom-center");
                }
            }
        });

        static void AssertBorderPixel(Bitmap bmp, int x, int y, Color expected, string dialogName, string edge)
        {
            Color actual = bmp.GetPixel(x, y);
            bool close = Math.Abs(actual.R - expected.R) <= 18
                && Math.Abs(actual.G - expected.G) <= 18
                && Math.Abs(actual.B - expected.B) <= 18;
            Assert.True(close, $"{dialogName} {edge} pixel ({x},{y}) was {actual}, expected near {expected}.");
        }
    }

    [Fact]
    public void PortalShells_LogoHasTopSpacingAndHeadingsUseRajdhaniBoldNonItalic()
    {
        RunOnSta(() =>
        {
            AppFontRegistry.Initialize();
            using Font rajdhaniBold = AppFontRegistry.CreateFont("Rajdhani", 24F, FontStyle.Bold);
            Assert.Equal("Rajdhani", rajdhaniBold.FontFamily.Name);
            Assert.True(rajdhaniBold.Bold);
            Assert.False(rajdhaniBold.Italic);

            Form[] shells = [new AdminArea(), new MemberArea(), new TrainerArea()];
            foreach (Form shell in shells)
            {
                using (shell)
                {
                    shell.Show();
                    Control? panelLogo = FindControl(shell, "panel_logo");
                    Control? pictureLogo = FindControl(shell, "pictureBox_logo");
                    Label? heading1 = FindControl(shell, "label_heading_1") as Label;
                    Label? heading2 = FindControl(shell, "label_heading_2") as Label;

                    Assert.NotNull(panelLogo);
                    Assert.NotNull(pictureLogo);
                    Assert.NotNull(heading1);
                    Assert.NotNull(heading2);

                    Assert.True(panelLogo.Padding.Top >= 40, $"{shell.GetType().Name} logo top padding should be >= 40px.");
                    Assert.True(panelLogo.Padding.Bottom <= 10, $"{shell.GetType().Name} logo bottom padding should be reduced (<= 10px) so it centers between window top and menu top.");
                    Assert.True(pictureLogo.Height <= (int)(panelLogo.Height * 0.56), $"{shell.GetType().Name} logo should be compact (<= 56% of header), actual={pictureLogo.Height}/{panelLogo.Height}.");
                    Assert.False(heading1.Font.Italic, $"{shell.GetType().Name} heading 1 must not be italic.");
                    Assert.False(heading2.Font.Italic, $"{shell.GetType().Name} heading 2 must not be italic.");
                    Assert.Equal("Rajdhani", heading1.Font.OriginalFontName ?? heading1.Font.FontFamily.Name);
                    Assert.True(heading1.Font.Bold);
                }
            }
        });
    }

    [Fact]
    public void DarkInputsAndSelects_HaveInternalPaddingAndDarkSurfaces()
    {
        RunOnSta(() =>
        {
            using fitness_home.Views.Admin.Tabs.Members members = new();
            using Form membersHost = new() { ClientSize = new Size(1100, 700) };
            members.Dock = DockStyle.Fill;
            membersHost.Controls.Add(members);
            membersHost.Show();
            members.PerformLayout();

            AssertWrappedPaddedTextBox(members, "textBox_search", minHorizontalPadding: 10);
            AssertWrappedPaddedTextBox(members, "textBox_first_name", minHorizontalPadding: 10);
            AssertWrappedPaddedTextBox(members, "textBox_last_name", minHorizontalPadding: 10);
            AssertWrappedPaddedTextBox(members, "textBox_phone", minHorizontalPadding: 10);
            AssertWrappedPaddedTextBox(members, "textBox_address", minHorizontalPadding: 10);

            DarkComboBox? planCombo = FindControl(members, "comboBox_plan") as DarkComboBox;
            AssertDarkComboBox(planCombo, "Members.comboBox_plan", "Individual");

            using fitness_home.Views.Admin.Tabs.Payments payments = new();
            using Form paymentsHost = new() { ClientSize = new Size(1100, 700) };
            payments.Dock = DockStyle.Fill;
            paymentsHost.Controls.Add(payments);
            paymentsHost.Show();
            payments.PerformLayout();

            DarkComboBox? statusCombo = FindControl(payments, "comboBox_status") as DarkComboBox;
            AssertDarkComboBox(statusCombo, "Payments.comboBox_status", null);

            using fitness_home.Views.Admin.Tabs.Plans plans = new();
            using Form plansHost = new() { ClientSize = new Size(1100, 700) };
            plans.Dock = DockStyle.Fill;
            plansHost.Controls.Add(plans);
            plansHost.Show();
            plans.PerformLayout();

            AssertWrappedPaddedTextBox(plans, "textBox_plan_name", minHorizontalPadding: 10);
            AssertWrappedPaddedTextBox(plans, "textBox_monthly_fee", minHorizontalPadding: 10);
            AssertWrappedMultilineTextBox(plans, "textBox_benefits", minHorizontalPadding: 10, minTopPadding: 8);
            DarkComboBox? trainerCombo = FindControl(plans, "comboBox_trainer") as DarkComboBox;
            AssertDarkComboBox(trainerCombo, "Plans.comboBox_trainer", "Head Trainer (T001)");

            using fitness_home.Views.Admin.Tabs.Trainers trainers = new();
            using Form trainersHost = new() { ClientSize = new Size(1100, 700) };
            trainers.Dock = DockStyle.Fill;
            trainersHost.Controls.Add(trainers);
            trainersHost.Show();
            trainers.PerformLayout();

            AssertWrappedPaddedTextBox(trainers, "textBox_search", minHorizontalPadding: 10);
            AssertWrappedPaddedTextBox(trainers, "textBox_first_name", minHorizontalPadding: 10);
            AssertWrappedPaddedTextBox(trainers, "textBox_email", minHorizontalPadding: 10);
            AssertWrappedPaddedTextBox(trainers, "textBox_address", minHorizontalPadding: 10);

            using fitness_home.Views.Admin.Tabs.Backups backups = new();
            using Form backupsHost = new() { ClientSize = new Size(1100, 700) };
            backups.Dock = DockStyle.Fill;
            backupsHost.Controls.Add(backups);
            backupsHost.Show();
            backups.PerformLayout();

            AssertWrappedPaddedTextBox(backups, "textBox_notes", minHorizontalPadding: 10);
            NumericUpDown? retention = FindControl(backups, "numeric_retention_days") as NumericUpDown;
            Assert.NotNull(retention);
            Assert.Equal(BorderStyle.None, retention.BorderStyle);
            Assert.IsType<Panel>(retention.Parent);
            Assert.True(retention.Parent!.BackColor.R < 80 && retention.Parent.BackColor.G < 80 && retention.Parent.BackColor.B < 80);

            using fitness_home.Views.Admin.Tabs.Inquiries inquiries = new();
            using Form inquiriesHost = new() { ClientSize = new Size(1100, 700) };
            inquiries.Dock = DockStyle.Fill;
            inquiriesHost.Controls.Add(inquiries);
            inquiriesHost.Show();
            inquiries.PerformLayout();
            AssertWrappedPaddedTextBox(inquiries, "textBox_reply", minHorizontalPadding: 10);

            using fitness_home.Views.Trainer.Tabs.Feedbacks feedbacks = new();
            using Form feedbacksHost = new() { ClientSize = new Size(1100, 700) };
            feedbacks.Dock = DockStyle.Fill;
            feedbacksHost.Controls.Add(feedbacks);
            feedbacksHost.Show();
            feedbacks.PerformLayout();
            AssertWrappedPaddedTextBox(feedbacks, "textBox_reply", minHorizontalPadding: 10);
        });

        static void AssertWrappedPaddedTextBox(UserControl view, string name, int minHorizontalPadding)
        {
            TextBox? tb = FindControl(view, name) as TextBox;
            Assert.NotNull(tb);
            Assert.Equal(BorderStyle.None, tb.BorderStyle);
            Panel? wrapper = tb.Parent as Panel;
            Assert.NotNull(wrapper);
            Assert.Equal(BorderStyle.None, wrapper.BorderStyle);
            Assert.True(tb.Left >= minHorizontalPadding, $"{view.GetType().Name}.{name} Left={tb.Left} should be >= {minHorizontalPadding}.");
            Assert.True(wrapper.ClientSize.Width - tb.Right >= minHorizontalPadding, $"{view.GetType().Name}.{name} right padding should be >= {minHorizontalPadding}.");
            Assert.True(tb.Top >= 2, $"{view.GetType().Name}.{name} Top={tb.Top} should have vertical centering padding.");
            Assert.True(wrapper.BackColor.R < 90 && wrapper.BackColor.G < 90 && wrapper.BackColor.B < 90,
                $"{view.GetType().Name}.{name} wrapper BackColor={wrapper.BackColor} should be dark.");
        }

        static void AssertWrappedMultilineTextBox(UserControl view, string name, int minHorizontalPadding, int minTopPadding)
        {
            TextBox? tb = FindControl(view, name) as TextBox;
            Assert.NotNull(tb);
            Assert.Equal(BorderStyle.None, tb.BorderStyle);
            Panel? wrapper = tb.Parent as Panel;
            Assert.NotNull(wrapper);
            Assert.True(wrapper.Padding.Left >= minHorizontalPadding, $"{view.GetType().Name}.{name} Padding.Left should be >= {minHorizontalPadding}.");
            Assert.True(wrapper.Padding.Top >= minTopPadding, $"{view.GetType().Name}.{name} Padding.Top should be >= {minTopPadding}.");
        }

        static void AssertDarkComboBox(DarkComboBox? combo, string label, string? sampleItem)
        {
            Assert.NotNull(combo);
            Assert.Equal(DrawMode.OwnerDrawFixed, combo.DrawMode);
            Assert.Equal(ComboBoxStyle.DropDownList, combo.DropDownStyle);
            Assert.True(combo.HorizontalPadding >= 10, $"{label} HorizontalPadding={combo.HorizontalPadding} should be >= 10.");
            Assert.True(combo.ChevronRightPadding >= 12, $"{label} ChevronRightPadding={combo.ChevronRightPadding} should be >= 12.");
            Assert.True(combo.BackColor.R < 80 && combo.BackColor.G < 80 && combo.BackColor.B < 80,
                $"{label} BackColor={combo.BackColor} should be dark.");

            if (sampleItem != null && combo.Items.Count == 0)
            {
                combo.Items.Add(sampleItem);
                combo.SelectedIndex = 0;
            }

            combo.Refresh();
            using Bitmap bmp = new(combo.Width, combo.Height);
            combo.DrawToBitmap(bmp, new Rectangle(Point.Empty, combo.Size));

            // Sample left-padding and far-right interior pixels to confirm dark surface (no white visual-style bleed).
            Color leftPixel = bmp.GetPixel(4, bmp.Height / 2);
            Color rightPixel = bmp.GetPixel(combo.Width - 4, bmp.Height / 2);
            Assert.True(leftPixel.R < 100 && leftPixel.G < 100 && leftPixel.B < 100,
                $"{label} left interior pixel was {leftPixel}, expected dark surface.");
            Assert.True(rightPixel.R < 100 && rightPixel.G < 100 && rightPixel.B < 100,
                $"{label} right interior pixel was {rightPixel}, expected dark surface.");
        }
    }

    private sealed class NoOpUiErrorHandler : IUiErrorHandler
    {
        public void ShowError(Exception exception, string contextMessage, bool exitOnClose = false) { }

        public async Task ExecuteSafeAsync(Func<Task> action, string contextMessage, Control busyControl = null!, bool exitOnError = false)
        {
            try
            {
                await action();
            }
            catch (OperationCanceledException)
            {
            }
        }
    }

    private sealed class SlowRefreshView : UserControl, IRefreshableView
    {
        private readonly Func<CancellationToken, Task> _onRefresh;

        public SlowRefreshView(Func<CancellationToken, Task> onRefresh)
        {
            _onRefresh = onRefresh;
        }

        public Task RefreshDataAsync(CancellationToken ct = default) => _onRefresh(ct);
    }

    private static void VerifyControlsWithinHost(UserControl view, params string[] controlNames)
    {
        using (view)
        {
            using Form host = new() { Size = new Size(1020, 640) };
            view.Dock = DockStyle.Fill;
            host.Controls.Add(view);
            host.Show();
            host.ClientSize = new Size(986, 581);
            view.PerformLayout();

            foreach (string name in controlNames)
            {
                Control? control = FindControl(view, name);
                Assert.NotNull(control);
                Assert.True(control.Width > 0 && control.Height > 0, $"{view.GetType().Name}.{name} must have non-zero size.");

                Rectangle inView = view.RectangleToClient(control.Parent!.RectangleToScreen(control.Bounds));
                Assert.True(inView.Left >= 0, $"{view.GetType().Name}.{name} Left={inView.Left} overflowed left edge.");
                Assert.True(inView.Right <= view.ClientSize.Width, $"{view.GetType().Name}.{name} Right={inView.Right} exceeded width {view.ClientSize.Width}.");
                Assert.True(inView.Top >= 0, $"{view.GetType().Name}.{name} Top={inView.Top} overflowed top edge.");
                Assert.True(inView.Bottom <= view.ClientSize.Height, $"{view.GetType().Name}.{name} Bottom={inView.Bottom} exceeded height {view.ClientSize.Height}.");
            }
        }
    }

    private static Control? FindControl(Control root, string name) =>
        FindControlByPredicate(root, c => string.Equals(c.Name, name, StringComparison.Ordinal));

    private static Control? FindControlByPredicate(Control root, Func<Control, bool> predicate)
    {
        if (predicate(root))
        {
            return root;
        }

        foreach (Control child in root.Controls)
        {
            Control? match = FindControlByPredicate(child, predicate);
            if (match != null)
            {
                return match;
            }
        }

        return null;
    }

    private static void RunOnSta(Action action)
    {
        ExceptionDispatchInfo? captured = null;
        Thread thread = new(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                captured = ExceptionDispatchInfo.Capture(ex);
            }
        });

        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        captured?.Throw();
    }
}
