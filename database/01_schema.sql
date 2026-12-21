IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [migration_id] nvarchar(150) NOT NULL,
        [product_version] nvarchar(32) NOT NULL,
        CONSTRAINT [pk___ef_migrations_history] PRIMARY KEY ([migration_id])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261102113304_InitialCreate'
)
BEGIN
    CREATE TABLE [account] (
        [id] bigint NOT NULL IDENTITY,
        [username] varchar(50) NOT NULL,
        [password_hash] varchar(100) NOT NULL,
        [full_name] nvarchar(100) NOT NULL,
        [email] varchar(100) NOT NULL,
        [phone] varchar(20) NULL,
        [date_of_birth] date NULL,
        [gender] char(1) NULL,
        [address] nvarchar(255) NULL,
        [role] varchar(20) NOT NULL,
        [active] bit NOT NULL,
        [last_login_at] datetime2(0) NULL,
        [created_at] datetime2(0) NOT NULL DEFAULT (SYSDATETIME()),
        [updated_at] datetime2(0) NULL,
        CONSTRAINT [pk_account] PRIMARY KEY ([id]),
        CONSTRAINT [CK_account_gender] CHECK ([gender] IS NULL OR [gender] IN ('M','F','O')),
        CONSTRAINT [CK_account_role] CHECK ([role] IN ('ADMIN','MANAGER','STAFF','STUDENT'))
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261102113304_InitialCreate'
)
BEGIN
    CREATE TABLE [customer] (
        [id] bigint NOT NULL IDENTITY,
        [full_name] nvarchar(100) NOT NULL,
        [email] varchar(100) NULL,
        [phone] varchar(20) NULL,
        [address] nvarchar(255) NULL,
        [notes] nvarchar(500) NULL,
        [created_at] datetime2(0) NOT NULL DEFAULT (SYSDATETIME()),
        [updated_at] datetime2(0) NULL,
        CONSTRAINT [pk_customer] PRIMARY KEY ([id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261102113304_InitialCreate'
)
BEGIN
    CREATE TABLE [staff_profile] (
        [id] bigint NOT NULL IDENTITY,
        [account_id] bigint NOT NULL,
        [staff_code] varchar(20) NOT NULL,
        [position] nvarchar(100) NULL,
        [joined_date] date NOT NULL,
        [classes_in_charge] nvarchar(255) NULL,
        [subjects_in_charge] nvarchar(255) NULL,
        [qualification] nvarchar(255) NULL,
        [notes] nvarchar(max) NULL,
        [created_at] datetime2(0) NOT NULL DEFAULT (SYSDATETIME()),
        [updated_at] datetime2(0) NULL,
        CONSTRAINT [pk_staff_profile] PRIMARY KEY ([id]),
        CONSTRAINT [fk_staff_profile_account_account_id] FOREIGN KEY ([account_id]) REFERENCES [account] ([id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261102113304_InitialCreate'
)
BEGIN
    CREATE TABLE [student_profile] (
        [id] bigint NOT NULL IDENTITY,
        [account_id] bigint NOT NULL,
        [student_code] varchar(20) NOT NULL,
        [enrollment_date] date NOT NULL,
        [course_name] nvarchar(100) NOT NULL,
        [class_name] nvarchar(50) NULL,
        [enrollment_status] varchar(20) NOT NULL,
        [notes] nvarchar(max) NULL,
        [created_at] datetime2(0) NOT NULL DEFAULT (SYSDATETIME()),
        [updated_at] datetime2(0) NULL,
        CONSTRAINT [pk_student_profile] PRIMARY KEY ([id]),
        CONSTRAINT [CK_student_profile_status] CHECK ([enrollment_status] IN ('STUDYING','GRADUATED','SUSPENDED','DROPPED')),
        CONSTRAINT [fk_student_profile_account_account_id] FOREIGN KEY ([account_id]) REFERENCES [account] ([id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261102113304_InitialCreate'
)
BEGIN
    CREATE TABLE [competition] (
        [id] bigint NOT NULL IDENTITY,
        [code] varchar(20) NOT NULL,
        [title] nvarchar(200) NOT NULL,
        [description] nvarchar(max) NULL,
        [rules] nvarchar(max) NULL,
        [start_date] date NOT NULL,
        [end_date] date NOT NULL,
        [status] varchar(20) NOT NULL,
        [published_at] datetime2(0) NULL,
        [published_by] bigint NULL,
        [cover_image_path] varchar(500) NULL,
        [result_remarks] nvarchar(max) NULL,
        [created_by] bigint NOT NULL,
        [created_at] datetime2(0) NOT NULL DEFAULT (SYSDATETIME()),
        [updated_at] datetime2(0) NULL,
        CONSTRAINT [pk_competition] PRIMARY KEY ([id]),
        CONSTRAINT [CK_competition_dates] CHECK ([end_date] >= [start_date]),
        CONSTRAINT [CK_competition_status] CHECK ([status] IN ('UPCOMING','ONGOING','CLOSED','GRADED')),
        CONSTRAINT [fk_competition_staff_profiles_created_by] FOREIGN KEY ([created_by]) REFERENCES [staff_profile] ([id]) ON DELETE NO ACTION,
        CONSTRAINT [fk_competition_staff_profiles_published_by] FOREIGN KEY ([published_by]) REFERENCES [staff_profile] ([id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261102113304_InitialCreate'
)
BEGIN
    CREATE TABLE [exhibition] (
        [id] bigint NOT NULL IDENTITY,
        [name] nvarchar(200) NOT NULL,
        [description] nvarchar(max) NULL,
        [venue] nvarchar(255) NOT NULL,
        [city] nvarchar(100) NOT NULL,
        [organizer] nvarchar(200) NULL,
        [start_date] date NOT NULL,
        [end_date] date NOT NULL,
        [status] varchar(20) NOT NULL,
        [created_by] bigint NOT NULL,
        [created_at] datetime2(0) NOT NULL DEFAULT (SYSDATETIME()),
        [updated_at] datetime2(0) NULL,
        CONSTRAINT [pk_exhibition] PRIMARY KEY ([id]),
        CONSTRAINT [CK_exhibition_dates] CHECK ([end_date] >= [start_date]),
        CONSTRAINT [CK_exhibition_status] CHECK ([status] IN ('UPCOMING','ONGOING','FINISHED')),
        CONSTRAINT [fk_exhibition_staff_profiles_created_by] FOREIGN KEY ([created_by]) REFERENCES [staff_profile] ([id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261102113304_InitialCreate'
)
BEGIN
    CREATE TABLE [competition_award] (
        [id] bigint NOT NULL IDENTITY,
        [competition_id] bigint NOT NULL,
        [award_name] nvarchar(100) NOT NULL,
        [rank_no] int NOT NULL,
        [prize_value] decimal(18,2) NOT NULL,
        [prize_description] nvarchar(500) NULL,
        [quantity] int NOT NULL,
        [created_at] datetime2(0) NOT NULL DEFAULT (SYSDATETIME()),
        [updated_at] datetime2(0) NULL,
        CONSTRAINT [pk_competition_award] PRIMARY KEY ([id]),
        CONSTRAINT [CK_competition_award_prize] CHECK ([prize_value] >= 0),
        CONSTRAINT [CK_competition_award_quantity] CHECK ([quantity] > 0),
        CONSTRAINT [CK_competition_award_rank] CHECK ([rank_no] >= 1),
        CONSTRAINT [fk_competition_award_competitions_competition_id] FOREIGN KEY ([competition_id]) REFERENCES [competition] ([id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261102113304_InitialCreate'
)
BEGIN
    CREATE TABLE [submission] (
        [id] bigint NOT NULL IDENTITY,
        [competition_id] bigint NOT NULL,
        [student_id] bigint NOT NULL,
        [title] nvarchar(150) NOT NULL,
        [image_path] varchar(500) NOT NULL,
        [thumbnail_path] varchar(500) NULL,
        [original_file_name] nvarchar(255) NOT NULL,
        [file_size] bigint NOT NULL,
        [text_type] varchar(20) NOT NULL,
        [text_content] nvarchar(4000) NOT NULL,
        [description] nvarchar(2000) NOT NULL,
        [submitted_at] datetime2(0) NOT NULL DEFAULT (SYSDATETIME()),
        [created_at] datetime2(0) NOT NULL DEFAULT (SYSDATETIME()),
        [updated_at] datetime2(0) NULL,
        CONSTRAINT [pk_submission] PRIMARY KEY ([id]),
        CONSTRAINT [CK_submission_size] CHECK ([file_size] > 0),
        CONSTRAINT [CK_submission_text_type] CHECK ([text_type] IN ('POEM','QUOTATION','STORY','OTHER')),
        CONSTRAINT [fk_submission_competition_competition_id] FOREIGN KEY ([competition_id]) REFERENCES [competition] ([id]) ON DELETE NO ACTION,
        CONSTRAINT [fk_submission_student_profile_student_id] FOREIGN KEY ([student_id]) REFERENCES [student_profile] ([id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261102113304_InitialCreate'
)
BEGIN
    CREATE TABLE [award_issued] (
        [id] bigint NOT NULL IDENTITY,
        [competition_award_id] bigint NOT NULL,
        [submission_id] bigint NOT NULL,
        [issued_by] bigint NOT NULL,
        [issued_date] date NOT NULL DEFAULT (CAST(SYSDATETIME() AS date)),
        [remarks] nvarchar(max) NULL,
        [created_at] datetime2(0) NOT NULL DEFAULT (SYSDATETIME()),
        [updated_at] datetime2(0) NULL,
        CONSTRAINT [pk_award_issued] PRIMARY KEY ([id]),
        CONSTRAINT [fk_award_issued_competition_awards_competition_award_id] FOREIGN KEY ([competition_award_id]) REFERENCES [competition_award] ([id]) ON DELETE NO ACTION,
        CONSTRAINT [fk_award_issued_staff_profiles_issued_by] FOREIGN KEY ([issued_by]) REFERENCES [staff_profile] ([id]) ON DELETE NO ACTION,
        CONSTRAINT [fk_award_issued_submissions_submission_id] FOREIGN KEY ([submission_id]) REFERENCES [submission] ([id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261102113304_InitialCreate'
)
BEGIN
    CREATE TABLE [evaluation] (
        [id] bigint NOT NULL IDENTITY,
        [submission_id] bigint NOT NULL,
        [evaluated_by] bigint NOT NULL,
        [rating] varchar(20) NOT NULL,
        [positive_points] nvarchar(max) NULL,
        [negative_points] nvarchar(max) NULL,
        [improvement_areas] nvarchar(max) NULL,
        [evaluated_at] datetime2(0) NOT NULL DEFAULT (SYSDATETIME()),
        [created_at] datetime2(0) NOT NULL DEFAULT (SYSDATETIME()),
        [updated_at] datetime2(0) NULL,
        CONSTRAINT [pk_evaluation] PRIMARY KEY ([id]),
        CONSTRAINT [CK_evaluation_dq_reason] CHECK ([rating] <> 'DISQUALIFIED' OR [negative_points] IS NOT NULL),
        CONSTRAINT [CK_evaluation_rating] CHECK ([rating] IN ('BEST','BETTER','GOOD','MODERATE','NORMAL','DISQUALIFIED')),
        CONSTRAINT [fk_evaluation_staff_profiles_evaluated_by] FOREIGN KEY ([evaluated_by]) REFERENCES [staff_profile] ([id]) ON DELETE NO ACTION,
        CONSTRAINT [fk_evaluation_submissions_submission_id] FOREIGN KEY ([submission_id]) REFERENCES [submission] ([id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261102113304_InitialCreate'
)
BEGIN
    CREATE TABLE [exhibition_entry] (
        [id] bigint NOT NULL IDENTITY,
        [exhibition_id] bigint NOT NULL,
        [submission_id] bigint NOT NULL,
        [asking_price] decimal(18,2) NOT NULL,
        [status] varchar(20) NOT NULL,
        [reject_reason] nvarchar(500) NULL,
        [sold_price] decimal(18,2) NULL,
        [sold_date] date NULL,
        [customer_id] bigint NULL,
        [paid_to_student] bit NOT NULL,
        [paid_amount] decimal(18,2) NULL,
        [paid_date] date NULL,
        [proposed_by] bigint NOT NULL,
        [reviewed_by] bigint NULL,
        [notes] nvarchar(500) NULL,
        [created_at] datetime2(0) NOT NULL DEFAULT (SYSDATETIME()),
        [updated_at] datetime2(0) NULL,
        CONSTRAINT [pk_exhibition_entry] PRIMARY KEY ([id]),
        CONSTRAINT [CK_entry_asking_price] CHECK ([asking_price] > 0),
        CONSTRAINT [CK_entry_paid] CHECK ([paid_to_student] = 0 OR ([status] = 'SOLD' AND [paid_amount] IS NOT NULL AND [paid_date] IS NOT NULL)),
        CONSTRAINT [CK_entry_paid_amount] CHECK ([paid_amount] IS NULL OR [paid_amount] >= 0),
        CONSTRAINT [CK_entry_paid_date] CHECK ([paid_date] IS NULL OR [sold_date] IS NULL OR [paid_date] >= [sold_date]),
        CONSTRAINT [CK_entry_reject] CHECK ([status] <> 'REJECTED' OR [reject_reason] IS NOT NULL),
        CONSTRAINT [CK_entry_sold] CHECK ([status] <> 'SOLD' OR ([sold_price] IS NOT NULL AND [sold_date] IS NOT NULL AND [customer_id] IS NOT NULL)),
        CONSTRAINT [CK_entry_sold_price] CHECK ([sold_price] IS NULL OR [sold_price] > 0),
        CONSTRAINT [CK_entry_status] CHECK ([status] IN ('PENDING','ACCEPTED','REJECTED','SOLD','UNSOLD')),
        CONSTRAINT [fk_exhibition_entry_account_proposed_by] FOREIGN KEY ([proposed_by]) REFERENCES [account] ([id]) ON DELETE NO ACTION,
        CONSTRAINT [fk_exhibition_entry_customer_customer_id] FOREIGN KEY ([customer_id]) REFERENCES [customer] ([id]) ON DELETE NO ACTION,
        CONSTRAINT [fk_exhibition_entry_exhibition_exhibition_id] FOREIGN KEY ([exhibition_id]) REFERENCES [exhibition] ([id]) ON DELETE NO ACTION,
        CONSTRAINT [fk_exhibition_entry_staff_profiles_reviewed_by] FOREIGN KEY ([reviewed_by]) REFERENCES [staff_profile] ([id]) ON DELETE NO ACTION,
        CONSTRAINT [fk_exhibition_entry_submissions_submission_id] FOREIGN KEY ([submission_id]) REFERENCES [submission] ([id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261102113304_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_account_role] ON [account] ([role]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261102113304_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [UX_account_email] ON [account] ([email]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261102113304_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [UX_account_username] ON [account] ([username]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261102113304_InitialCreate'
)
BEGIN
    CREATE INDEX [ix_award_issued_competition_award_id] ON [award_issued] ([competition_award_id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261102113304_InitialCreate'
)
BEGIN
    CREATE INDEX [ix_award_issued_issued_by] ON [award_issued] ([issued_by]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261102113304_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [UX_award_issued_submission] ON [award_issued] ([submission_id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261102113304_InitialCreate'
)
BEGIN
    CREATE INDEX [ix_competition_created_by] ON [competition] ([created_by]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261102113304_InitialCreate'
)
BEGIN
    CREATE INDEX [ix_competition_published_by] ON [competition] ([published_by]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261102113304_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_competition_status_dates] ON [competition] ([status], [start_date], [end_date]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261102113304_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [UX_competition_code] ON [competition] ([code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261102113304_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [UX_competition_award_name] ON [competition_award] ([competition_id], [award_name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261102113304_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_customer_phone] ON [customer] ([phone]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261102113304_InitialCreate'
)
BEGIN
    CREATE INDEX [ix_evaluation_evaluated_by] ON [evaluation] ([evaluated_by]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261102113304_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_evaluation_rating] ON [evaluation] ([rating]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261102113304_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [UX_evaluation_submission] ON [evaluation] ([submission_id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261102113304_InitialCreate'
)
BEGIN
    CREATE INDEX [ix_exhibition_created_by] ON [exhibition] ([created_by]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261102113304_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_entry_exhibition_status] ON [exhibition_entry] ([exhibition_id], [status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261102113304_InitialCreate'
)
BEGIN
    CREATE INDEX [ix_exhibition_entry_customer_id] ON [exhibition_entry] ([customer_id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261102113304_InitialCreate'
)
BEGIN
    CREATE INDEX [ix_exhibition_entry_proposed_by] ON [exhibition_entry] ([proposed_by]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261102113304_InitialCreate'
)
BEGIN
    CREATE INDEX [ix_exhibition_entry_reviewed_by] ON [exhibition_entry] ([reviewed_by]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261102113304_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_entry_active_submission] ON [exhibition_entry] ([submission_id]) WHERE [status] IN (''PENDING'',''ACCEPTED'')');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261102113304_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [UX_staff_profile_account] ON [staff_profile] ([account_id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261102113304_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [UX_staff_profile_staff_code] ON [staff_profile] ([staff_code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261102113304_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_student_profile_class_name] ON [student_profile] ([class_name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261102113304_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [UX_student_profile_account] ON [student_profile] ([account_id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261102113304_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [UX_student_profile_student_code] ON [student_profile] ([student_code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261102113304_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_submission_competition_submitted] ON [submission] ([competition_id], [submitted_at]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261102113304_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_submission_student] ON [submission] ([student_id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261102113304_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [UX_submission_competition_student] ON [submission] ([competition_id], [student_id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261102113304_InitialCreate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([migration_id], [product_version])
    VALUES (N'20261102113304_InitialCreate', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261109042442_OptionalFeatures'
)
BEGIN
    CREATE TABLE [audit_log] (
        [id] bigint NOT NULL IDENTITY,
        [account_id] bigint NULL,
        [username] varchar(50) NULL,
        [action] varchar(50) NOT NULL,
        [entity] varchar(50) NULL,
        [entity_id] bigint NULL,
        [details] nvarchar(500) NULL,
        [ip_address] varchar(45) NULL,
        [created_at] datetime2(0) NOT NULL DEFAULT (SYSDATETIME()),
        [updated_at] datetime2(0) NULL,
        CONSTRAINT [pk_audit_log] PRIMARY KEY ([id]),
        CONSTRAINT [fk_audit_log_account_account_id] FOREIGN KEY ([account_id]) REFERENCES [account] ([id]) ON DELETE SET NULL
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261109042442_OptionalFeatures'
)
BEGIN
    CREATE TABLE [notification] (
        [id] bigint NOT NULL IDENTITY,
        [account_id] bigint NOT NULL,
        [title] nvarchar(150) NOT NULL,
        [message] nvarchar(1000) NOT NULL,
        [link] varchar(255) NULL,
        [is_read] bit NOT NULL,
        [created_at] datetime2(0) NOT NULL DEFAULT (SYSDATETIME()),
        [updated_at] datetime2(0) NULL,
        CONSTRAINT [pk_notification] PRIMARY KEY ([id]),
        CONSTRAINT [fk_notification_account_account_id] FOREIGN KEY ([account_id]) REFERENCES [account] ([id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261109042442_OptionalFeatures'
)
BEGIN
    CREATE TABLE [password_reset_token] (
        [id] bigint NOT NULL IDENTITY,
        [account_id] bigint NOT NULL,
        [token_hash] char(64) NOT NULL,
        [expires_at] datetime2 NOT NULL,
        [used_at] datetime2 NULL,
        [created_at] datetime2(0) NOT NULL DEFAULT (SYSDATETIME()),
        [updated_at] datetime2(0) NULL,
        CONSTRAINT [pk_password_reset_token] PRIMARY KEY ([id]),
        CONSTRAINT [fk_password_reset_token_account_account_id] FOREIGN KEY ([account_id]) REFERENCES [account] ([id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261109042442_OptionalFeatures'
)
BEGIN
    CREATE INDEX [IX_audit_log_account] ON [audit_log] ([account_id], [created_at]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261109042442_OptionalFeatures'
)
BEGIN
    CREATE INDEX [IX_audit_log_created_at] ON [audit_log] ([created_at]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261109042442_OptionalFeatures'
)
BEGIN
    CREATE INDEX [IX_notification_account_read] ON [notification] ([account_id], [is_read], [created_at]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261109042442_OptionalFeatures'
)
BEGIN
    CREATE INDEX [ix_password_reset_token_account_id] ON [password_reset_token] ([account_id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261109042442_OptionalFeatures'
)
BEGIN
    CREATE UNIQUE INDEX [UX_password_reset_token_hash] ON [password_reset_token] ([token_hash]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261109042442_OptionalFeatures'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([migration_id], [product_version])
    VALUES (N'20261109042442_OptionalFeatures', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261119140912_RolesTeacherAndAuditHistory'
)
BEGIN
    ALTER TABLE [account] DROP CONSTRAINT [CK_account_role];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261119140912_RolesTeacherAndAuditHistory'
)
BEGIN
    DECLARE @var nvarchar(max);
    SELECT @var = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[audit_log]') AND [c].[name] = N'details');
    IF @var IS NOT NULL EXEC(N'ALTER TABLE [audit_log] DROP CONSTRAINT ' + @var + ';');
    ALTER TABLE [audit_log] ALTER COLUMN [details] nvarchar(1000) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261119140912_RolesTeacherAndAuditHistory'
)
BEGIN
    ALTER TABLE [audit_log] ADD [category] varchar(20) NOT NULL DEFAULT 'OTHER';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261119140912_RolesTeacherAndAuditHistory'
)
BEGIN
    EXEC(N'UPDATE audit_log SET category = ''LOGIN'' WHERE action IN (''LOGIN'', ''LOGIN_FAILED'', ''LOGOUT'');');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261119140912_RolesTeacherAndAuditHistory'
)
BEGIN
    ALTER TABLE [audit_log] ADD [competition_id] bigint NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261119140912_RolesTeacherAndAuditHistory'
)
BEGIN
    ALTER TABLE [audit_log] ADD [exhibition_id] bigint NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261119140912_RolesTeacherAndAuditHistory'
)
BEGIN
    ALTER TABLE [audit_log] ADD [submission_id] bigint NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261119140912_RolesTeacherAndAuditHistory'
)
BEGIN
    ALTER TABLE [audit_log] ADD [summary] nvarchar(300) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261119140912_RolesTeacherAndAuditHistory'
)
BEGIN
    ALTER TABLE [audit_log] ADD [target_account_id] bigint NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261119140912_RolesTeacherAndAuditHistory'
)
BEGIN
    CREATE INDEX [IX_audit_log_competition] ON [audit_log] ([competition_id], [created_at]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261119140912_RolesTeacherAndAuditHistory'
)
BEGIN
    CREATE INDEX [IX_audit_log_exhibition] ON [audit_log] ([exhibition_id], [created_at]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261119140912_RolesTeacherAndAuditHistory'
)
BEGIN
    CREATE INDEX [IX_audit_log_submission] ON [audit_log] ([submission_id], [created_at]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261119140912_RolesTeacherAndAuditHistory'
)
BEGIN
    CREATE INDEX [IX_audit_log_target_account] ON [audit_log] ([target_account_id], [created_at]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261119140912_RolesTeacherAndAuditHistory'
)
BEGIN
    EXEC(N'ALTER TABLE [audit_log] ADD CONSTRAINT [CK_audit_log_category] CHECK ([category] IN (''LOGIN'',''ACCOUNT'',''COMPETITION'',''SUBMISSION'',''GRADING'',''AWARD'',''EXHIBITION'',''SALE'',''OTHER''))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261119140912_RolesTeacherAndAuditHistory'
)
BEGIN
    UPDATE account SET role = 'STAFF' WHERE role = 'MANAGER';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261119140912_RolesTeacherAndAuditHistory'
)
BEGIN
    EXEC(N'ALTER TABLE [account] ADD CONSTRAINT [CK_account_role] CHECK ([role] IN (''ADMIN'',''STAFF'',''TEACHER'',''STUDENT''))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261119140912_RolesTeacherAndAuditHistory'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([migration_id], [product_version])
    VALUES (N'20261119140912_RolesTeacherAndAuditHistory', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261120110116_JuryCriteriaImages'
)
BEGIN
    ALTER TABLE [evaluation] ADD [total_score] decimal(9,4) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261120110116_JuryCriteriaImages'
)
BEGIN
    CREATE TABLE [competition_judge] (
        [id] bigint NOT NULL IDENTITY,
        [competition_id] bigint NOT NULL,
        [judge_id] bigint NOT NULL,
        [is_chair] bit NOT NULL,
        [created_at] datetime2(0) NOT NULL DEFAULT (SYSDATETIME()),
        [updated_at] datetime2(0) NULL,
        CONSTRAINT [pk_competition_judge] PRIMARY KEY ([id]),
        CONSTRAINT [fk_competition_judge_competition_competition_id] FOREIGN KEY ([competition_id]) REFERENCES [competition] ([id]) ON DELETE CASCADE,
        CONSTRAINT [fk_competition_judge_staff_profiles_judge_id] FOREIGN KEY ([judge_id]) REFERENCES [staff_profile] ([id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261120110116_JuryCriteriaImages'
)
BEGIN
    CREATE TABLE [grading_criterion] (
        [id] bigint NOT NULL IDENTITY,
        [name] nvarchar(100) NOT NULL,
        [description] nvarchar(500) NULL,
        [active] bit NOT NULL DEFAULT CAST(1 AS bit),
        [created_at] datetime2(0) NOT NULL DEFAULT (SYSDATETIME()),
        [updated_at] datetime2(0) NULL,
        CONSTRAINT [pk_grading_criterion] PRIMARY KEY ([id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261120110116_JuryCriteriaImages'
)
BEGIN
    CREATE TABLE [judge_evaluation] (
        [id] bigint NOT NULL IDENTITY,
        [submission_id] bigint NOT NULL,
        [judge_id] bigint NOT NULL,
        [disqualified] bit NOT NULL,
        [total_score] decimal(5,2) NULL,
        [positive_points] nvarchar(max) NULL,
        [negative_points] nvarchar(max) NULL,
        [improvement_areas] nvarchar(max) NULL,
        [evaluated_at] datetime2(0) NOT NULL DEFAULT (SYSDATETIME()),
        [created_at] datetime2(0) NOT NULL DEFAULT (SYSDATETIME()),
        [updated_at] datetime2(0) NULL,
        CONSTRAINT [pk_judge_evaluation] PRIMARY KEY ([id]),
        CONSTRAINT [CK_judge_evaluation_dq] CHECK ([disqualified] = 0 OR ([negative_points] IS NOT NULL AND [total_score] IS NULL)),
        CONSTRAINT [CK_judge_evaluation_total] CHECK ([total_score] IS NULL OR ([total_score] >= 0 AND [total_score] <= 100)),
        CONSTRAINT [fk_judge_evaluation_staff_profiles_judge_id] FOREIGN KEY ([judge_id]) REFERENCES [staff_profile] ([id]) ON DELETE NO ACTION,
        CONSTRAINT [fk_judge_evaluation_submissions_submission_id] FOREIGN KEY ([submission_id]) REFERENCES [submission] ([id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261120110116_JuryCriteriaImages'
)
BEGIN
    CREATE TABLE [rating_threshold] (
        [id] bigint NOT NULL IDENTITY,
        [rating] varchar(20) NOT NULL,
        [min_score] decimal(5,2) NOT NULL,
        [created_at] datetime2(0) NOT NULL DEFAULT (SYSDATETIME()),
        [updated_at] datetime2(0) NULL,
        CONSTRAINT [pk_rating_threshold] PRIMARY KEY ([id]),
        CONSTRAINT [CK_rating_threshold_rating] CHECK ([rating] IN ('BEST','BETTER','GOOD','MODERATE')),
        CONSTRAINT [CK_rating_threshold_score] CHECK ([min_score] >= 0 AND [min_score] <= 100)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261120110116_JuryCriteriaImages'
)
BEGIN
    CREATE TABLE [submission_image] (
        [id] bigint NOT NULL IDENTITY,
        [submission_id] bigint NOT NULL,
        [image_path] varchar(500) NOT NULL,
        [thumbnail_path] varchar(500) NULL,
        [original_file_name] nvarchar(255) NOT NULL,
        [file_size] bigint NOT NULL,
        [content_type] varchar(20) NOT NULL,
        [sort_order] int NOT NULL,
        [is_cover] bit NOT NULL,
        [created_at] datetime2(0) NOT NULL DEFAULT (SYSDATETIME()),
        [updated_at] datetime2(0) NULL,
        CONSTRAINT [pk_submission_image] PRIMARY KEY ([id]),
        CONSTRAINT [CK_submission_image_type] CHECK ([content_type] IN ('image/jpeg','image/png','image/webp')),
        CONSTRAINT [fk_submission_image_submission_submission_id] FOREIGN KEY ([submission_id]) REFERENCES [submission] ([id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261120110116_JuryCriteriaImages'
)
BEGIN
    CREATE TABLE [competition_criterion] (
        [id] bigint NOT NULL IDENTITY,
        [competition_id] bigint NOT NULL,
        [criterion_id] bigint NOT NULL,
        [weight_percent] decimal(5,2) NOT NULL,
        [sort_order] int NOT NULL,
        [created_at] datetime2(0) NOT NULL DEFAULT (SYSDATETIME()),
        [updated_at] datetime2(0) NULL,
        CONSTRAINT [pk_competition_criterion] PRIMARY KEY ([id]),
        CONSTRAINT [CK_competition_criterion_weight] CHECK ([weight_percent] > 0 AND [weight_percent] <= 100),
        CONSTRAINT [fk_competition_criterion_competition_competition_id] FOREIGN KEY ([competition_id]) REFERENCES [competition] ([id]) ON DELETE CASCADE,
        CONSTRAINT [fk_competition_criterion_grading_criteria_criterion_id] FOREIGN KEY ([criterion_id]) REFERENCES [grading_criterion] ([id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261120110116_JuryCriteriaImages'
)
BEGIN
    CREATE TABLE [judge_score] (
        [id] bigint NOT NULL IDENTITY,
        [judge_evaluation_id] bigint NOT NULL,
        [competition_criterion_id] bigint NOT NULL,
        [score] decimal(5,2) NOT NULL,
        [comment] nvarchar(1000) NULL,
        [created_at] datetime2(0) NOT NULL DEFAULT (SYSDATETIME()),
        [updated_at] datetime2(0) NULL,
        CONSTRAINT [pk_judge_score] PRIMARY KEY ([id]),
        CONSTRAINT [CK_judge_score_range] CHECK ([score] >= 0 AND [score] <= 100),
        CONSTRAINT [fk_judge_score_competition_criterion_competition_criterion_id] FOREIGN KEY ([competition_criterion_id]) REFERENCES [competition_criterion] ([id]),
        CONSTRAINT [fk_judge_score_judge_evaluation_judge_evaluation_id] FOREIGN KEY ([judge_evaluation_id]) REFERENCES [judge_evaluation] ([id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261120110116_JuryCriteriaImages'
)
BEGIN
    CREATE INDEX [ix_competition_criterion_criterion_id] ON [competition_criterion] ([criterion_id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261120110116_JuryCriteriaImages'
)
BEGIN
    CREATE UNIQUE INDEX [UX_competition_criterion] ON [competition_criterion] ([competition_id], [criterion_id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261120110116_JuryCriteriaImages'
)
BEGIN
    CREATE INDEX [IX_competition_judge_judge] ON [competition_judge] ([judge_id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261120110116_JuryCriteriaImages'
)
BEGIN
    CREATE UNIQUE INDEX [UX_competition_judge] ON [competition_judge] ([competition_id], [judge_id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261120110116_JuryCriteriaImages'
)
BEGIN
    CREATE UNIQUE INDEX [UX_grading_criterion_name] ON [grading_criterion] ([name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261120110116_JuryCriteriaImages'
)
BEGIN
    CREATE INDEX [IX_judge_evaluation_judge] ON [judge_evaluation] ([judge_id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261120110116_JuryCriteriaImages'
)
BEGIN
    CREATE UNIQUE INDEX [UX_judge_evaluation] ON [judge_evaluation] ([submission_id], [judge_id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261120110116_JuryCriteriaImages'
)
BEGIN
    CREATE INDEX [ix_judge_score_competition_criterion_id] ON [judge_score] ([competition_criterion_id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261120110116_JuryCriteriaImages'
)
BEGIN
    CREATE UNIQUE INDEX [UX_judge_score] ON [judge_score] ([judge_evaluation_id], [competition_criterion_id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261120110116_JuryCriteriaImages'
)
BEGIN
    CREATE UNIQUE INDEX [UX_rating_threshold_rating] ON [rating_threshold] ([rating]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261120110116_JuryCriteriaImages'
)
BEGIN
    CREATE INDEX [IX_submission_image_order] ON [submission_image] ([submission_id], [sort_order]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261120110116_JuryCriteriaImages'
)
BEGIN

    INSERT INTO submission_image (submission_id, image_path, thumbnail_path, original_file_name, file_size, content_type, sort_order, is_cover, created_at)
    SELECT s.id, s.image_path, s.thumbnail_path, s.original_file_name, s.file_size,
           CASE LOWER(RIGHT(s.image_path, 5)) WHEN '.webp' THEN 'image/webp'
                ELSE CASE LOWER(RIGHT(s.image_path, 4)) WHEN '.png' THEN 'image/png' ELSE 'image/jpeg' END END,
           0, 1, SYSDATETIME()
    FROM submission s
    WHERE NOT EXISTS (SELECT 1 FROM submission_image i WHERE i.submission_id = s.id);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261120110116_JuryCriteriaImages'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([migration_id], [product_version])
    VALUES (N'20261120110116_JuryCriteriaImages', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261124033936_CompetitionTimeline'
)
BEGIN
    CREATE TABLE [competition_milestone] (
        [id] bigint NOT NULL IDENTITY,
        [competition_id] bigint NOT NULL,
        [date] date NOT NULL,
        [title] nvarchar(100) NOT NULL,
        [content] nvarchar(1000) NULL,
        [sort_order] int NOT NULL,
        [created_at] datetime2(0) NOT NULL DEFAULT (SYSDATETIME()),
        [updated_at] datetime2(0) NULL,
        CONSTRAINT [pk_competition_milestone] PRIMARY KEY ([id]),
        CONSTRAINT [fk_competition_milestone_competition_competition_id] FOREIGN KEY ([competition_id]) REFERENCES [competition] ([id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261124033936_CompetitionTimeline'
)
BEGIN
    CREATE INDEX [IX_competition_milestone_date] ON [competition_milestone] ([competition_id], [date], [sort_order]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261124033936_CompetitionTimeline'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([migration_id], [product_version])
    VALUES (N'20261124033936_CompetitionTimeline', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261125111626_RichTextFields'
)
BEGIN
    DECLARE @var1 nvarchar(max);
    SELECT @var1 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[submission]') AND [c].[name] = N'text_content');
    IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [submission] DROP CONSTRAINT ' + @var1 + ';');
    ALTER TABLE [submission] ALTER COLUMN [text_content] nvarchar(max) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261125111626_RichTextFields'
)
BEGIN
    DECLARE @var2 nvarchar(max);
    SELECT @var2 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[submission]') AND [c].[name] = N'description');
    IF @var2 IS NOT NULL EXEC(N'ALTER TABLE [submission] DROP CONSTRAINT ' + @var2 + ';');
    ALTER TABLE [submission] ALTER COLUMN [description] nvarchar(max) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261125111626_RichTextFields'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([migration_id], [product_version])
    VALUES (N'20261125111626_RichTextFields', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261126024853_DeviceTokens'
)
BEGIN
    CREATE TABLE [device_token] (
        [id] bigint NOT NULL IDENTITY,
        [account_id] bigint NOT NULL,
        [token] varchar(512) NOT NULL,
        [platform] varchar(20) NOT NULL,
        [last_seen_at] datetime2(0) NOT NULL,
        [created_at] datetime2(0) NOT NULL DEFAULT (SYSDATETIME()),
        [updated_at] datetime2(0) NULL,
        CONSTRAINT [pk_device_token] PRIMARY KEY ([id]),
        CONSTRAINT [fk_device_token_account_account_id] FOREIGN KEY ([account_id]) REFERENCES [account] ([id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261126024853_DeviceTokens'
)
BEGIN
    CREATE INDEX [IX_device_token_account] ON [device_token] ([account_id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261126024853_DeviceTokens'
)
BEGIN
    CREATE UNIQUE INDEX [UX_device_token_token] ON [device_token] ([token]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261126024853_DeviceTokens'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([migration_id], [product_version])
    VALUES (N'20261126024853_DeviceTokens', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261126034853_SessionSecurity'
)
BEGIN
    ALTER TABLE [account] ADD [security_stamp] varchar(36) NOT NULL DEFAULT (LOWER(REPLACE(CONVERT(varchar(36), NEWID()), '-', '')));
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261126034853_SessionSecurity'
)
BEGIN
    CREATE INDEX [IX_audit_log_username_action] ON [audit_log] ([username], [action], [created_at]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261126034853_SessionSecurity'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([migration_id], [product_version])
    VALUES (N'20261126034853_SessionSecurity', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261129121712_AwardMinScore'
)
BEGIN
    ALTER TABLE [competition_award] ADD [min_score] decimal(5,2) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261129121712_AwardMinScore'
)
BEGIN
    EXEC(N'ALTER TABLE [competition_award] ADD CONSTRAINT [CK_competition_award_min_score] CHECK ([min_score] IS NULL OR ([min_score] >= 0 AND [min_score] <= 100))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261129121712_AwardMinScore'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([migration_id], [product_version])
    VALUES (N'20261129121712_AwardMinScore', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261129121932_PostPublishCorrections'
)
BEGIN
    ALTER TABLE [submission] ADD [disqualified_at] datetime2(0) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261129121932_PostPublishCorrections'
)
BEGIN
    ALTER TABLE [submission] ADD [disqualified_reason] nvarchar(1000) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261129121932_PostPublishCorrections'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([migration_id], [product_version])
    VALUES (N'20261129121932_PostPublishCorrections', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261129152415_ExhibitionLifecycleAndRowVersion'
)
BEGIN
    DROP INDEX [UX_entry_active_submission] ON [exhibition_entry];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261129152415_ExhibitionLifecycleAndRowVersion'
)
BEGIN
    ALTER TABLE [exhibition_entry] DROP CONSTRAINT [CK_entry_reject];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261129152415_ExhibitionLifecycleAndRowVersion'
)
BEGIN
    ALTER TABLE [exhibition_entry] DROP CONSTRAINT [CK_entry_status];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261129152415_ExhibitionLifecycleAndRowVersion'
)
BEGIN
    ALTER TABLE [exhibition] DROP CONSTRAINT [CK_exhibition_status];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261129152415_ExhibitionLifecycleAndRowVersion'
)
BEGIN
    ALTER TABLE [judge_evaluation] ADD [row_version] rowversion NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261129152415_ExhibitionLifecycleAndRowVersion'
)
BEGIN
    ALTER TABLE [exhibition_entry] ADD [row_version] rowversion NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261129152415_ExhibitionLifecycleAndRowVersion'
)
BEGIN
    ALTER TABLE [exhibition] ADD [cancel_reason] nvarchar(500) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261129152415_ExhibitionLifecycleAndRowVersion'
)
BEGIN
    ALTER TABLE [exhibition] ADD [cancelled_at] datetime2(0) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261129152415_ExhibitionLifecycleAndRowVersion'
)
BEGIN
    ALTER TABLE [exhibition] ADD [row_version] rowversion NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261129152415_ExhibitionLifecycleAndRowVersion'
)
BEGIN
    ALTER TABLE [award_issued] ADD [row_version] rowversion NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261129152415_ExhibitionLifecycleAndRowVersion'
)
BEGIN
    CREATE UNIQUE INDEX [UX_entry_submission_exhibition] ON [exhibition_entry] ([submission_id], [exhibition_id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261129152415_ExhibitionLifecycleAndRowVersion'
)
BEGIN
    EXEC(N'ALTER TABLE [exhibition_entry] ADD CONSTRAINT [CK_entry_reject] CHECK ([status] NOT IN (''REJECTED'',''WITHDRAWN'') OR [reject_reason] IS NOT NULL)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261129152415_ExhibitionLifecycleAndRowVersion'
)
BEGIN
    EXEC(N'ALTER TABLE [exhibition_entry] ADD CONSTRAINT [CK_entry_status] CHECK ([status] IN (''PENDING'',''ACCEPTED'',''REJECTED'',''SOLD'',''UNSOLD'',''WITHDRAWN''))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261129152415_ExhibitionLifecycleAndRowVersion'
)
BEGIN
    EXEC(N'ALTER TABLE [exhibition] ADD CONSTRAINT [CK_exhibition_cancel] CHECK (([status] = ''CANCELLED'' AND [cancelled_at] IS NOT NULL AND [cancel_reason] IS NOT NULL) OR ([status] <> ''CANCELLED'' AND [cancelled_at] IS NULL))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261129152415_ExhibitionLifecycleAndRowVersion'
)
BEGIN
    EXEC(N'ALTER TABLE [exhibition] ADD CONSTRAINT [CK_exhibition_status] CHECK ([status] IN (''UPCOMING'',''ONGOING'',''FINISHED'',''CANCELLED''))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261129152415_ExhibitionLifecycleAndRowVersion'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([migration_id], [product_version])
    VALUES (N'20261129152415_ExhibitionLifecycleAndRowVersion', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261130104514_MilestoneTypes'
)
BEGIN
    ALTER TABLE [competition_milestone] ADD [type] varchar(20) NOT NULL DEFAULT 'OTHER';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261130104514_MilestoneTypes'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_competition_milestone_type] ON [competition_milestone] ([competition_id], [type]) WHERE [type] <> ''OTHER''');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261130104514_MilestoneTypes'
)
BEGIN
    EXEC(N'ALTER TABLE [competition_milestone] ADD CONSTRAINT [CK_competition_milestone_type] CHECK ([type] IN (''OTHER'',''ANNOUNCED'',''GRADING_START'',''GRADING_END'',''RESULTS''))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261130104514_MilestoneTypes'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([migration_id], [product_version])
    VALUES (N'20261130104514_MilestoneTypes', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261130110023_RemoveAwardMinScore'
)
BEGIN
    ALTER TABLE [competition_award] DROP CONSTRAINT [CK_competition_award_min_score];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261130110023_RemoveAwardMinScore'
)
BEGIN
    DECLARE @var3 nvarchar(max);
    SELECT @var3 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[competition_award]') AND [c].[name] = N'min_score');
    IF @var3 IS NOT NULL EXEC(N'ALTER TABLE [competition_award] DROP CONSTRAINT ' + @var3 + ';');
    ALTER TABLE [competition_award] DROP COLUMN [min_score];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261130110023_RemoveAwardMinScore'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([migration_id], [product_version])
    VALUES (N'20261130110023_RemoveAwardMinScore', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261201051208_ExhibitionInvitations'
)
BEGIN
    CREATE TABLE [exhibition_invitation] (
        [id] bigint NOT NULL IDENTITY,
        [exhibition_id] bigint NOT NULL,
        [submission_id] bigint NOT NULL,
        [invited_by] bigint NOT NULL,
        [message] nvarchar(500) NULL,
        [respond_by] date NOT NULL,
        [status] varchar(20) NOT NULL,
        [responded_at] datetime2 NULL,
        [decline_reason] nvarchar(300) NULL,
        [entry_id] bigint NULL,
        [row_version] rowversion NULL,
        [created_at] datetime2(0) NOT NULL DEFAULT (SYSDATETIME()),
        [updated_at] datetime2(0) NULL,
        CONSTRAINT [pk_exhibition_invitation] PRIMARY KEY ([id]),
        CONSTRAINT [CK_invitation_status] CHECK ([status] IN ('PENDING','ACCEPTED','DECLINED','WITHDRAWN','EXPIRED')),
        CONSTRAINT [fk_exhibition_invitation_exhibition_entry_entry_id] FOREIGN KEY ([entry_id]) REFERENCES [exhibition_entry] ([id]) ON DELETE SET NULL,
        CONSTRAINT [fk_exhibition_invitation_exhibition_exhibition_id] FOREIGN KEY ([exhibition_id]) REFERENCES [exhibition] ([id]) ON DELETE CASCADE,
        CONSTRAINT [fk_exhibition_invitation_staff_profiles_invited_by] FOREIGN KEY ([invited_by]) REFERENCES [staff_profile] ([id]) ON DELETE NO ACTION,
        CONSTRAINT [fk_exhibition_invitation_submissions_submission_id] FOREIGN KEY ([submission_id]) REFERENCES [submission] ([id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261201051208_ExhibitionInvitations'
)
BEGIN
    CREATE INDEX [ix_exhibition_invitation_entry_id] ON [exhibition_invitation] ([entry_id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261201051208_ExhibitionInvitations'
)
BEGIN
    CREATE INDEX [ix_exhibition_invitation_invited_by] ON [exhibition_invitation] ([invited_by]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261201051208_ExhibitionInvitations'
)
BEGIN
    CREATE INDEX [IX_invitation_exhibition_status] ON [exhibition_invitation] ([exhibition_id], [status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261201051208_ExhibitionInvitations'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_invitation_pending] ON [exhibition_invitation] ([submission_id], [exhibition_id]) WHERE [status] = ''PENDING''');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261201051208_ExhibitionInvitations'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([migration_id], [product_version])
    VALUES (N'20261201051208_ExhibitionInvitations', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261214111640_ExhibitionOffers'
)
BEGIN
    ALTER TABLE [exhibition_entry] DROP CONSTRAINT [CK_entry_asking_price];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261214111640_ExhibitionOffers'
)
BEGIN
    ALTER TABLE [submission] ADD [exhibition_offer] varchar(10) NOT NULL DEFAULT 'NONE';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261214111640_ExhibitionOffers'
)
BEGIN
    ALTER TABLE [submission] ADD [offer_price] decimal(18,2) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261214111640_ExhibitionOffers'
)
BEGIN
    DECLARE @var4 nvarchar(max);
    SELECT @var4 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[exhibition_entry]') AND [c].[name] = N'asking_price');
    IF @var4 IS NOT NULL EXEC(N'ALTER TABLE [exhibition_entry] DROP CONSTRAINT ' + @var4 + ';');
    ALTER TABLE [exhibition_entry] ALTER COLUMN [asking_price] decimal(18,2) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261214111640_ExhibitionOffers'
)
BEGIN
    EXEC(N'ALTER TABLE [submission] ADD CONSTRAINT [CK_submission_offer] CHECK ([exhibition_offer] IN (''NONE'',''DISPLAY'',''SALE''))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261214111640_ExhibitionOffers'
)
BEGIN
    EXEC(N'ALTER TABLE [submission] ADD CONSTRAINT [CK_submission_offer_price] CHECK (([exhibition_offer] = ''SALE'' AND [offer_price] > 0) OR ([exhibition_offer] <> ''SALE'' AND [offer_price] IS NULL))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261214111640_ExhibitionOffers'
)
BEGIN
    EXEC(N'ALTER TABLE [exhibition_entry] ADD CONSTRAINT [CK_entry_asking_price] CHECK ([asking_price] IS NULL OR [asking_price] > 0)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261214111640_ExhibitionOffers'
)
BEGIN
    EXEC(N'ALTER TABLE [exhibition_entry] ADD CONSTRAINT [CK_entry_for_sale] CHECK ([status] NOT IN (''SOLD'',''UNSOLD'') OR [asking_price] IS NOT NULL)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261214111640_ExhibitionOffers'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([migration_id], [product_version])
    VALUES (N'20261214111640_ExhibitionOffers', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261219115452_CompetitionTimes'
)
BEGIN
    ALTER TABLE [competition] DROP CONSTRAINT [CK_competition_dates];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261219115452_CompetitionTimes'
)
BEGIN
    DROP INDEX [IX_competition_milestone_date] ON [competition_milestone];
    DECLARE @var5 nvarchar(max);
    SELECT @var5 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[competition_milestone]') AND [c].[name] = N'date');
    IF @var5 IS NOT NULL EXEC(N'ALTER TABLE [competition_milestone] DROP CONSTRAINT ' + @var5 + ';');
    ALTER TABLE [competition_milestone] ALTER COLUMN [date] datetime2(0) NOT NULL;
    CREATE INDEX [IX_competition_milestone_date] ON [competition_milestone] ([competition_id], [date], [sort_order]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261219115452_CompetitionTimes'
)
BEGIN
    DROP INDEX [IX_competition_status_dates] ON [competition];
    DECLARE @var6 nvarchar(max);
    SELECT @var6 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[competition]') AND [c].[name] = N'start_date');
    IF @var6 IS NOT NULL EXEC(N'ALTER TABLE [competition] DROP CONSTRAINT ' + @var6 + ';');
    ALTER TABLE [competition] ALTER COLUMN [start_date] datetime2(0) NOT NULL;
    CREATE INDEX [IX_competition_status_dates] ON [competition] ([status], [start_date], [end_date]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261219115452_CompetitionTimes'
)
BEGIN
    DROP INDEX [IX_competition_status_dates] ON [competition];
    DECLARE @var7 nvarchar(max);
    SELECT @var7 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[competition]') AND [c].[name] = N'end_date');
    IF @var7 IS NOT NULL EXEC(N'ALTER TABLE [competition] DROP CONSTRAINT ' + @var7 + ';');
    ALTER TABLE [competition] ALTER COLUMN [end_date] datetime2(0) NOT NULL;
    CREATE INDEX [IX_competition_status_dates] ON [competition] ([status], [start_date], [end_date]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261219115452_CompetitionTimes'
)
BEGIN
    UPDATE [competition] SET [end_date] = DATEADD(second, 86399, [end_date]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261219115452_CompetitionTimes'
)
BEGIN
    UPDATE [competition_milestone] SET [date] = DATEADD(second, 86399, [date]) WHERE [type] = 'GRADING_END';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261219115452_CompetitionTimes'
)
BEGIN
    EXEC(N'ALTER TABLE [competition] ADD CONSTRAINT [CK_competition_dates] CHECK ([end_date] >= [start_date])');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261219115452_CompetitionTimes'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([migration_id], [product_version])
    VALUES (N'20261219115452_CompetitionTimes', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261221044603_AutoPublishResults'
)
BEGIN
    ALTER TABLE [competition] ADD [auto_publish] bit NOT NULL DEFAULT CAST(1 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [migration_id] = N'20261221044603_AutoPublishResults'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([migration_id], [product_version])
    VALUES (N'20261221044603_AutoPublishResults', N'10.0.14');
END;

COMMIT;
GO

