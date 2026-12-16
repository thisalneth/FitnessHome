IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214063954_InitialCreate'
)
BEGIN
    CREATE TABLE [accounts] (
        [account_id] int NOT NULL IDENTITY,
        [role] varchar(24) NOT NULL,
        [email] varchar(100) NOT NULL,
        [password_hash] varchar(256) NOT NULL,
        [created_utc] datetime2 NOT NULL,
        CONSTRAINT [PK_accounts] PRIMARY KEY ([account_id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214063954_InitialCreate'
)
BEGIN
    CREATE TABLE [admins] (
        [admin_id] int NOT NULL IDENTITY,
        [first_name] varchar(50) NOT NULL,
        [last_name] varchar(50) NOT NULL,
        [nic] varchar(12) NULL,
        [email] varchar(100) NOT NULL,
        [phone] varchar(10) NOT NULL,
        [row_version] rowversion NOT NULL,
        CONSTRAINT [PK_admins] PRIMARY KEY ([admin_id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214063954_InitialCreate'
)
BEGIN
    CREATE TABLE [trainers] (
        [trainer_id] int NOT NULL IDENTITY,
        [first_name] varchar(50) NOT NULL,
        [last_name] varchar(50) NOT NULL,
        [dob] date NOT NULL,
        [nic] varchar(12) NULL,
        [gender] varchar(6) NOT NULL,
        [email] varchar(100) NOT NULL,
        [phone] varchar(10) NOT NULL,
        [address] varchar(255) NOT NULL,
        [salary] decimal(12,2) NOT NULL,
        [specialization] varchar(50) NOT NULL,
        [hired_date] date NOT NULL,
        [row_version] rowversion NOT NULL,
        CONSTRAINT [PK_trainers] PRIMARY KEY ([trainer_id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214063954_InitialCreate'
)
BEGIN
    CREATE TABLE [user_sessions] (
        [session_id] bigint NOT NULL IDENTITY,
        [account_id] int NOT NULL,
        [token_hash] char(64) NOT NULL,
        [machine_name] varchar(128) NOT NULL,
        [created_utc] datetime2 NOT NULL,
        [expires_utc] datetime2 NOT NULL,
        [revoked_utc] datetime2 NULL,
        CONSTRAINT [PK_user_sessions] PRIMARY KEY ([session_id]),
        CONSTRAINT [FK_user_sessions_accounts] FOREIGN KEY ([account_id]) REFERENCES [accounts] ([account_id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214063954_InitialCreate'
)
BEGIN
    CREATE TABLE [membership_plans] (
        [plan_id] int NOT NULL IDENTITY,
        [trainer_id] int NOT NULL,
        [plan_name] varchar(24) NOT NULL,
        [monthly_fee] decimal(9,2) NOT NULL,
        CONSTRAINT [PK_membership_plans] PRIMARY KEY ([plan_id]),
        CONSTRAINT [FK_membership_plans_trainers] FOREIGN KEY ([trainer_id]) REFERENCES [trainers] ([trainer_id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214063954_InitialCreate'
)
BEGIN
    CREATE TABLE [class_schedules] (
        [class_id] int NOT NULL IDENTITY,
        [class_name] varchar(50) NOT NULL,
        [trainer_id] int NOT NULL,
        [plan_id] int NOT NULL,
        [group_number] int NOT NULL,
        [class_date] date NOT NULL,
        [start_time] time NOT NULL,
        [end_time] time NOT NULL,
        CONSTRAINT [PK_class_schedules] PRIMARY KEY ([class_id]),
        CONSTRAINT [FK_class_schedules_membership_plans] FOREIGN KEY ([plan_id]) REFERENCES [membership_plans] ([plan_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_class_schedules_trainers] FOREIGN KEY ([trainer_id]) REFERENCES [trainers] ([trainer_id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214063954_InitialCreate'
)
BEGIN
    CREATE TABLE [members] (
        [member_id] int NOT NULL IDENTITY,
        [first_name] varchar(50) NOT NULL,
        [last_name] varchar(50) NOT NULL,
        [dob] date NOT NULL,
        [nic] varchar(12) NULL,
        [gender] varchar(6) NOT NULL,
        [email] varchar(100) NOT NULL,
        [phone] varchar(10) NOT NULL,
        [address] varchar(255) NOT NULL,
        [ec_name] varchar(100) NOT NULL,
        [ec_phone] varchar(10) NOT NULL,
        [plan_id] int NULL,
        [plan_expiry] date NULL,
        [row_version] rowversion NOT NULL,
        CONSTRAINT [PK_members] PRIMARY KEY ([member_id]),
        CONSTRAINT [FK_members_membership_plans] FOREIGN KEY ([plan_id]) REFERENCES [membership_plans] ([plan_id]) ON DELETE SET NULL
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214063954_InitialCreate'
)
BEGIN
    CREATE TABLE [plan_benefits] (
        [benefit_id] int NOT NULL IDENTITY,
        [plan_id] int NOT NULL,
        [benefit] varchar(200) NOT NULL,
        CONSTRAINT [PK_plan_benefits] PRIMARY KEY ([benefit_id]),
        CONSTRAINT [FK_plan_benefits_membership_plans] FOREIGN KEY ([plan_id]) REFERENCES [membership_plans] ([plan_id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214063954_InitialCreate'
)
BEGIN
    CREATE TABLE [attendances] (
        [attendance_id] int NOT NULL IDENTITY,
        [member_id] int NOT NULL,
        [class_id] int NOT NULL,
        [attendance_date] date NOT NULL,
        [status] tinyint NOT NULL,
        CONSTRAINT [PK_attendances] PRIMARY KEY ([attendance_id]),
        CONSTRAINT [FK_attendances_class_schedules] FOREIGN KEY ([class_id]) REFERENCES [class_schedules] ([class_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_attendances_members] FOREIGN KEY ([member_id]) REFERENCES [members] ([member_id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214063954_InitialCreate'
)
BEGIN
    CREATE TABLE [feedbacks] (
        [feedback_id] int NOT NULL IDENTITY,
        [member_id] int NOT NULL,
        [trainer_id] int NOT NULL,
        [message] varchar(200) NOT NULL,
        [submitted_date] date NOT NULL,
        CONSTRAINT [PK_feedbacks] PRIMARY KEY ([feedback_id]),
        CONSTRAINT [FK_feedbacks_members] FOREIGN KEY ([member_id]) REFERENCES [members] ([member_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_feedbacks_trainers] FOREIGN KEY ([trainer_id]) REFERENCES [trainers] ([trainer_id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214063954_InitialCreate'
)
BEGIN
    CREATE TABLE [member_assessments] (
        [member_id] int NOT NULL,
        [height_cm] smallint NOT NULL,
        [weight_kg] smallint NOT NULL,
        [activity_level] varchar(24) NOT NULL,
        [calorie_goal] smallint NOT NULL,
        [updated_utc] datetime2 NOT NULL,
        [row_version] rowversion NOT NULL,
        CONSTRAINT [PK_member_assessments] PRIMARY KEY ([member_id]),
        CONSTRAINT [FK_member_assessments_members] FOREIGN KEY ([member_id]) REFERENCES [members] ([member_id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214063954_InitialCreate'
)
BEGIN
    CREATE TABLE [member_groups] (
        [member_id] int NOT NULL,
        [plan_id] int NOT NULL,
        [group_number] int NOT NULL,
        CONSTRAINT [PK_member_groups] PRIMARY KEY ([member_id], [plan_id]),
        CONSTRAINT [FK_member_groups_members] FOREIGN KEY ([member_id]) REFERENCES [members] ([member_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_member_groups_membership_plans] FOREIGN KEY ([plan_id]) REFERENCES [membership_plans] ([plan_id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214063954_InitialCreate'
)
BEGIN
    CREATE TABLE [payment_transactions] (
        [transaction_id] int NOT NULL IDENTITY,
        [member_id] int NULL,
        [transaction_date] date NOT NULL,
        [payment_method] varchar(24) NOT NULL,
        [amount] decimal(9,2) NOT NULL,
        [remarks] varchar(50) NOT NULL,
        [status] varchar(12) NOT NULL,
        CONSTRAINT [PK_payment_transactions] PRIMARY KEY ([transaction_id]),
        CONSTRAINT [FK_payment_transactions_members] FOREIGN KEY ([member_id]) REFERENCES [members] ([member_id]) ON DELETE SET NULL
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214063954_InitialCreate'
)
BEGIN
    CREATE TABLE [plan_purchases] (
        [purchase_id] int NOT NULL IDENTITY,
        [plan_id] int NOT NULL,
        [member_id] int NOT NULL,
        [transaction_id] int NOT NULL,
        [expiration_date] date NOT NULL,
        CONSTRAINT [PK_plan_purchases] PRIMARY KEY ([purchase_id]),
        CONSTRAINT [FK_plan_purchases_members] FOREIGN KEY ([member_id]) REFERENCES [members] ([member_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_plan_purchases_membership_plans] FOREIGN KEY ([plan_id]) REFERENCES [membership_plans] ([plan_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_plan_purchases_payment_transactions] FOREIGN KEY ([transaction_id]) REFERENCES [payment_transactions] ([transaction_id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214063954_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [UX_accounts_email] ON [accounts] ([email]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214063954_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [UX_admins_email] ON [admins] ([email]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214063954_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_admins_nic] ON [admins] ([nic]) WHERE nic IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214063954_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_attendances_class_id] ON [attendances] ([class_id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214063954_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_attendances_date_status] ON [attendances] ([attendance_date], [status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214063954_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [UX_attendances_member_class_date] ON [attendances] ([member_id], [class_id], [attendance_date]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214063954_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_class_schedules_date] ON [class_schedules] ([class_date]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214063954_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_class_schedules_plan_group_date] ON [class_schedules] ([plan_id], [group_number], [class_date]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214063954_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_class_schedules_trainer_date] ON [class_schedules] ([trainer_id], [class_date]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214063954_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_feedbacks_member_id] ON [feedbacks] ([member_id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214063954_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_feedbacks_trainer_date] ON [feedbacks] ([trainer_id], [submitted_date]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214063954_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_member_groups_plan_group] ON [member_groups] ([plan_id], [group_number]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214063954_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_members_plan_id] ON [members] ([plan_id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214063954_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [UX_members_email] ON [members] ([email]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214063954_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_members_nic] ON [members] ([nic]) WHERE nic IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214063954_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_membership_plans_trainer_id] ON [membership_plans] ([trainer_id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214063954_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [UX_membership_plans_plan_name] ON [membership_plans] ([plan_name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214063954_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_payment_transactions_date_status] ON [payment_transactions] ([transaction_date], [status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214063954_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_payment_transactions_member_date] ON [payment_transactions] ([member_id], [transaction_date], [transaction_id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214063954_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_plan_benefits_plan_id] ON [plan_benefits] ([plan_id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214063954_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_plan_purchases_member_expiration] ON [plan_purchases] ([member_id], [expiration_date]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214063954_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_plan_purchases_plan_id] ON [plan_purchases] ([plan_id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214063954_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_plan_purchases_transaction_id] ON [plan_purchases] ([transaction_id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214063954_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [UX_trainers_email] ON [trainers] ([email]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214063954_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_trainers_nic] ON [trainers] ([nic]) WHERE nic IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214063954_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_user_sessions_account_id] ON [user_sessions] ([account_id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214063954_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [UX_user_sessions_token_hash] ON [user_sessions] ([token_hash]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214063954_InitialCreate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261214063954_InitialCreate', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214101457_CompleteOperationsAndSecurity'
)
BEGIN
    ALTER TABLE [class_schedules] ADD [is_canceled] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214101457_CompleteOperationsAndSecurity'
)
BEGIN
    ALTER TABLE [accounts] ADD [failed_login_attempts] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214101457_CompleteOperationsAndSecurity'
)
BEGIN
    ALTER TABLE [accounts] ADD [is_active] bit NOT NULL DEFAULT CAST(1 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214101457_CompleteOperationsAndSecurity'
)
BEGIN
    ALTER TABLE [accounts] ADD [lockout_end_utc] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214101457_CompleteOperationsAndSecurity'
)
BEGIN
    CREATE TABLE [inquiries] (
        [inquiry_id] int NOT NULL IDENTITY,
        [member_id] int NOT NULL,
        [recipient_role] varchar(24) NOT NULL,
        [trainer_id] int NULL,
        [subject] varchar(120) NOT NULL,
        [message] varchar(1000) NOT NULL,
        [submitted_utc] datetime2 NOT NULL,
        [status] varchar(16) NOT NULL,
        [reply_message] varchar(1000) NULL,
        [replied_utc] datetime2 NULL,
        CONSTRAINT [PK_inquiries] PRIMARY KEY ([inquiry_id]),
        CONSTRAINT [FK_inquiries_members] FOREIGN KEY ([member_id]) REFERENCES [members] ([member_id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_inquiries_trainers] FOREIGN KEY ([trainer_id]) REFERENCES [trainers] ([trainer_id]) ON DELETE SET NULL
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214101457_CompleteOperationsAndSecurity'
)
BEGIN
    CREATE TABLE [member_assessment_history] (
        [history_id] bigint NOT NULL IDENTITY,
        [member_id] int NOT NULL,
        [height_cm] smallint NOT NULL,
        [weight_kg] smallint NOT NULL,
        [activity_level] varchar(24) NOT NULL,
        [calorie_goal] smallint NOT NULL,
        [recorded_utc] datetime2 NOT NULL,
        CONSTRAINT [PK_member_assessment_history] PRIMARY KEY ([history_id]),
        CONSTRAINT [FK_member_assessment_history_members] FOREIGN KEY ([member_id]) REFERENCES [members] ([member_id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214101457_CompleteOperationsAndSecurity'
)
BEGIN
    CREATE INDEX [IX_user_sessions_account_revoked] ON [user_sessions] ([account_id], [revoked_utc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214101457_CompleteOperationsAndSecurity'
)
BEGIN
    CREATE INDEX [IX_members_plan_expiry] ON [members] ([plan_expiry]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214101457_CompleteOperationsAndSecurity'
)
BEGIN
    EXEC(N'ALTER TABLE [class_schedules] ADD CONSTRAINT [CK_class_schedules_group_number] CHECK (group_number >= 1)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214101457_CompleteOperationsAndSecurity'
)
BEGIN
    EXEC(N'ALTER TABLE [class_schedules] ADD CONSTRAINT [CK_class_schedules_time_order] CHECK (end_time > start_time)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214101457_CompleteOperationsAndSecurity'
)
BEGIN
    CREATE INDEX [IX_inquiries_member_id] ON [inquiries] ([member_id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214101457_CompleteOperationsAndSecurity'
)
BEGIN
    CREATE INDEX [IX_inquiries_recipient_status] ON [inquiries] ([recipient_role], [status], [submitted_utc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214101457_CompleteOperationsAndSecurity'
)
BEGIN
    CREATE INDEX [IX_inquiries_trainer_id] ON [inquiries] ([trainer_id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214101457_CompleteOperationsAndSecurity'
)
BEGIN
    CREATE INDEX [IX_member_assessment_history_member_recorded] ON [member_assessment_history] ([member_id], [recorded_utc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214101457_CompleteOperationsAndSecurity'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261214101457_CompleteOperationsAndSecurity', N'10.0.16');
END;

COMMIT;
GO

