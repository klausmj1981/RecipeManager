-- Ingredients list per recipe
CREATE TABLE RecipeIngredients (
    Id          INT             NOT NULL IDENTITY(1,1) PRIMARY KEY,
    RecipeId    INT             NOT NULL,
    SortOrder   INT             NOT NULL,
    Text        NVARCHAR(500)   NOT NULL,
    CONSTRAINT FK_RecipeIngredients_Recipe FOREIGN KEY (RecipeId) REFERENCES Recipes(Id) ON DELETE CASCADE
);

CREATE INDEX IX_RecipeIngredients_RecipeId ON RecipeIngredients (RecipeId);
