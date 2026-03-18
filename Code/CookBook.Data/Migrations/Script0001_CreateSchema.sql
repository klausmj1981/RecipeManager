-- Create Users table for ASP.NET Core Identity
CREATE TABLE Users (
    Id                  NVARCHAR(450)   NOT NULL PRIMARY KEY,
    UserName            NVARCHAR(256)   NOT NULL,
    NormalizedUserName  NVARCHAR(256)   NOT NULL,
    Email               NVARCHAR(256)   NULL,
    NormalizedEmail     NVARCHAR(256)   NULL,
    EmailConfirmed      BIT             NOT NULL DEFAULT 0,
    PasswordHash        NVARCHAR(MAX)   NULL,
    SecurityStamp       NVARCHAR(MAX)   NULL,
    ConcurrencyStamp    NVARCHAR(MAX)   NULL,
    PhoneNumber         NVARCHAR(MAX)   NULL,
    PhoneNumberConfirmed BIT            NOT NULL DEFAULT 0,
    TwoFactorEnabled    BIT             NOT NULL DEFAULT 0,
    LockoutEnd          DATETIMEOFFSET  NULL,
    LockoutEnabled      BIT             NOT NULL DEFAULT 0,
    AccessFailedCount   INT             NOT NULL DEFAULT 0
);

CREATE UNIQUE INDEX IX_Users_NormalizedUserName ON Users (NormalizedUserName);
CREATE INDEX IX_Users_NormalizedEmail ON Users (NormalizedEmail) WHERE NormalizedEmail IS NOT NULL;

-- Recipes table
CREATE TABLE Recipes (
    Id                  INT             NOT NULL IDENTITY(1,1) PRIMARY KEY,
    Title               NVARCHAR(255)   NOT NULL,
    ImagePath           NVARCHAR(500)   NULL,
    PrepTimeMinutes     INT             NOT NULL DEFAULT 0,
    CookTimeMinutes     INT             NOT NULL DEFAULT 0,
    Description         NVARCHAR(MAX)   NULL,
    Source              NVARCHAR(500)   NULL,
    Notes               NVARCHAR(MAX)   NULL,
    CreatedAt           DATETIME2       NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt           DATETIME2       NOT NULL DEFAULT GETUTCDATE()
);

-- Tags table
CREATE TABLE Tags (
    Id      INT             NOT NULL IDENTITY(1,1) PRIMARY KEY,
    Name    NVARCHAR(100)   NOT NULL
);

CREATE UNIQUE INDEX IX_Tags_Name ON Tags (Name);

-- RecipeTags junction table
CREATE TABLE RecipeTags (
    RecipeId    INT NOT NULL,
    TagId       INT NOT NULL,
    CONSTRAINT PK_RecipeTags PRIMARY KEY (RecipeId, TagId),
    CONSTRAINT FK_RecipeTags_Recipe FOREIGN KEY (RecipeId) REFERENCES Recipes(Id) ON DELETE CASCADE,
    CONSTRAINT FK_RecipeTags_Tag   FOREIGN KEY (TagId)    REFERENCES Tags(Id)    ON DELETE CASCADE
);

-- RecipeSteps table
CREATE TABLE RecipeSteps (
    Id          INT             NOT NULL IDENTITY(1,1) PRIMARY KEY,
    RecipeId    INT             NOT NULL,
    StepNumber  INT             NOT NULL,
    Instruction NVARCHAR(MAX)   NOT NULL,
    CONSTRAINT FK_RecipeSteps_Recipe FOREIGN KEY (RecipeId) REFERENCES Recipes(Id) ON DELETE CASCADE
);

CREATE INDEX IX_RecipeSteps_RecipeId ON RecipeSteps (RecipeId);
