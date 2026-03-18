/* ================================================================
   CookBook – Client-side JavaScript
   ================================================================ */

// ── Utility ───────────────────────────────────────────────────────

function escapeHtml(str) {
    return String(str)
        .replace(/&/g, '&amp;')
        .replace(/</g, '&lt;')
        .replace(/>/g, '&gt;')
        .replace(/"/g, '&quot;');
}

function updateTotal() {
    const prep  = parseInt(document.getElementById('prepTime')?.value)  || 0;
    const cook  = parseInt(document.getElementById('cookTime')?.value)   || 0;
    const total = document.getElementById('totalTime');
    if (total) total.value = prep + cook;
}

// ── Step helpers (global so import fill can call them) ────────────

function renumberSteps() {
    const container = document.getElementById('stepsContainer');
    if (!container) return;
    container.querySelectorAll('.step-row').forEach(function (row, idx) {
        const num = row.querySelector('.step-num');
        if (num) num.textContent = idx + 1;
        const textarea = row.querySelector('textarea');
        if (textarea) textarea.name = 'Steps[' + idx + ']';
        row.dataset.index = idx;
    });
}

function createStepRow(index, value) {
    const row = document.createElement('div');
    row.className = 'step-row';
    row.dataset.index = index;
    row.innerHTML =
        '<span class="step-num">' + (index + 1) + '</span>' +
        '<textarea name="Steps[' + index + ']" class="form-control step-textarea" ' +
        'rows="2" placeholder="Describe this step...">' + escapeHtml(value || '') + '</textarea>' +
        '<button type="button" class="btn btn-outline-danger btn-sm remove-step" title="Remove step">' +
        '<i class="bi bi-x-lg"></i></button>';

    row.querySelector('.remove-step').addEventListener('click', function () {
        row.remove();
        renumberSteps();
    });
    return row;
}

// ── Ingredient helpers (global so import fill can call them) ──────

function renumberIngredients() {
    const container = document.getElementById('ingredientsContainer');
    if (!container) return;
    container.querySelectorAll('.ingredient-row').forEach(function (row, idx) {
        const input = row.querySelector('input');
        if (input) input.name = 'Ingredients[' + idx + ']';
        row.dataset.index = idx;
    });
}

function createIngredientRow(index, value) {
    const row = document.createElement('div');
    row.className = 'ingredient-row';
    row.dataset.index = index;
    row.innerHTML =
        '<span class="drag-handle"><i class="bi bi-grip-vertical"></i></span>' +
        '<input type="text" name="Ingredients[' + index + ']" class="form-control" ' +
        'placeholder="e.g. 2 cups flour" value="' + escapeHtml(value || '') + '" />' +
        '<button type="button" class="btn btn-outline-danger btn-sm remove-ingredient" title="Remove ingredient">' +
        '<i class="bi bi-x-lg"></i></button>';

    row.querySelector('.remove-ingredient').addEventListener('click', function () {
        row.remove();
        renumberIngredients();
    });
    return row;
}

function initIngredientSortable() {
    const container = document.getElementById('ingredientsContainer');
    if (!container || typeof Sortable === 'undefined') return;
    Sortable.create(container, {
        handle: '.drag-handle',
        animation: 150,
        ghostClass: 'sortable-ghost',
        onEnd: function () {
            renumberIngredients();
        }
    });
}

// ── Fill form from imported data ──────────────────────────────────

function fillImportedRecipe(data) {
    const set = (name, val) => {
        const el = document.querySelector('[name="' + name + '"]');
        if (el && val != null) el.value = val;
    };

    set('Title', data.title);
    set('Description', data.description);
    set('Source', data.source);
    set('Notes', data.notes);

    if (data.prepTimeMinutes) {
        const el = document.getElementById('prepTime');
        if (el) el.value = data.prepTimeMinutes;
    }
    if (data.cookTimeMinutes) {
        const el = document.getElementById('cookTime');
        if (el) el.value = data.cookTimeMinutes;
    }
    updateTotal();

    // Image preview + hidden URL field
    if (data.imageUrl) {
        const hiddenUrl   = document.getElementById('importedImageUrl');
        const preview     = document.getElementById('imagePreview');
        const placeholder = document.getElementById('imagePreviewPlaceholder');
        if (hiddenUrl) hiddenUrl.value = data.imageUrl;
        if (preview) { preview.src = data.imageUrl; preview.classList.remove('d-none'); }
        if (placeholder) placeholder.style.display = 'none';
    }

    // Ingredients — replace any existing ones
    const ingredientsContainer = document.getElementById('ingredientsContainer');
    if (ingredientsContainer && data.ingredients && data.ingredients.length > 0) {
        ingredientsContainer.innerHTML = '';
        data.ingredients.forEach(function (ingredient, i) {
            ingredientsContainer.appendChild(createIngredientRow(i, ingredient));
        });
        initIngredientSortable();
    }

    // Steps — replace any existing ones
    const stepsContainer = document.getElementById('stepsContainer');
    if (stepsContainer && data.steps && data.steps.length > 0) {
        stepsContainer.innerHTML = '';
        data.steps.forEach(function (step, i) {
            stepsContainer.appendChild(createStepRow(i, step));
        });
    }

    // Tags — check checkboxes whose names match suggested tags
    if (data.suggestedTags && data.suggestedTags.length > 0) {
        const lowerSuggested = data.suggestedTags.map(t => t.toLowerCase());
        document.querySelectorAll('.tag-checkbox-label').forEach(function (label) {
            const tagName = label.textContent.trim().toLowerCase();
            if (lowerSuggested.includes(tagName)) {
                const cb = label.querySelector('.tag-checkbox');
                if (cb) { cb.checked = true; label.classList.add('selected'); }
            }
        });
    }

    document.getElementById('recipeForm')?.scrollIntoView({ behavior: 'smooth', block: 'start' });
}

// ── DOMContentLoaded wiring ───────────────────────────────────────

document.addEventListener('DOMContentLoaded', function () {

    // ── Image file preview ───────────────────────────────────────
    const imageInput = document.getElementById('imageInput');
    if (imageInput) {
        imageInput.addEventListener('change', function () {
            const file = this.files[0];
            if (!file) return;
            const preview     = document.getElementById('imagePreview');
            const placeholder = document.getElementById('imagePreviewPlaceholder');
            const hiddenUrl   = document.getElementById('importedImageUrl');

            const reader = new FileReader();
            reader.onload = function (e) {
                if (preview) { preview.src = e.target.result; preview.classList.remove('d-none'); }
                if (placeholder) placeholder.style.display = 'none';
                if (hiddenUrl) hiddenUrl.value = '';
            };
            reader.readAsDataURL(file);
        });
    }

    // ── Total time calculator ────────────────────────────────────
    document.getElementById('prepTime')?.addEventListener('input', updateTotal);
    document.getElementById('cookTime')?.addEventListener('input', updateTotal);

    // ── Tag checkbox visual toggling ─────────────────────────────
    document.querySelectorAll('.tag-checkbox').forEach(function (cb) {
        cb.addEventListener('change', function () {
            this.closest('.tag-checkbox-label')?.classList.toggle('selected', this.checked);
        });
    });

    // ── Dynamic ingredients ──────────────────────────────────────
    const ingredientsContainer = document.getElementById('ingredientsContainer');
    const addIngredientBtn     = document.getElementById('addIngredientBtn');

    if (ingredientsContainer) {
        // Wire up remove buttons on pre-rendered (server-side) ingredient rows
        ingredientsContainer.querySelectorAll('.remove-ingredient').forEach(function (btn) {
            btn.addEventListener('click', function () {
                btn.closest('.ingredient-row').remove();
                renumberIngredients();
            });
        });

        initIngredientSortable();
    }

    if (addIngredientBtn && ingredientsContainer) {
        addIngredientBtn.addEventListener('click', function () {
            const count  = ingredientsContainer.querySelectorAll('.ingredient-row').length;
            const newRow = createIngredientRow(count, '');
            ingredientsContainer.appendChild(newRow);
            newRow.querySelector('input').focus();
        });
    }

    // ── Dynamic steps ────────────────────────────────────────────
    const stepsContainer = document.getElementById('stepsContainer');
    const addStepBtn     = document.getElementById('addStepBtn');

    if (stepsContainer && addStepBtn) {
        stepsContainer.querySelectorAll('.remove-step').forEach(function (btn) {
            btn.addEventListener('click', function () {
                btn.closest('.step-row').remove();
                renumberSteps();
            });
        });

        addStepBtn.addEventListener('click', function () {
            const count  = stepsContainer.querySelectorAll('.step-row').length;
            const newRow = createStepRow(count, '');
            stepsContainer.appendChild(newRow);
            newRow.querySelector('textarea').focus();
        });
    }

    // ── Notes auto-save ──────────────────────────────────────────
    const notesEl     = document.getElementById('notesEditable');
    const statusEl    = document.getElementById('notesSaveStatus');

    if (notesEl && statusEl) {
        let lastSaved = notesEl.value;

        notesEl.addEventListener('blur', async function () {
            const current = notesEl.value;
            if (current === lastSaved) return;

            const recipeId = notesEl.dataset.recipeId;
            statusEl.textContent = 'Saving…';
            statusEl.className = 'notes-save-status ms-2 saving';

            try {
                const response = await fetch('/Recipe/SaveNotes', {
                    method:  'POST',
                    headers: { 'Content-Type': 'application/json' },
                    body:    JSON.stringify({ id: parseInt(recipeId), notes: current })
                });

                if (!response.ok) throw new Error('Server error');

                lastSaved = current;
                statusEl.textContent = 'Saved';
                statusEl.className = 'notes-save-status ms-2 saved';
                setTimeout(function () { statusEl.textContent = ''; statusEl.className = 'notes-save-status ms-2'; }, 2000);

            } catch (e) {
                statusEl.textContent = 'Save failed';
                statusEl.className = 'notes-save-status ms-2 save-error';
            }
        });
    }

    // ── Tag filter (recipe overview) ─────────────────────────────
    const tagFilterBar = document.getElementById('tagFilterBar');

    if (tagFilterBar) {
        const cards        = document.querySelectorAll('#recipeGrid .recipe-card');
        const noResults    = document.getElementById('noFilterResults');
        const filterCount  = document.getElementById('filterCount');
        const activeTagIds = new Set(); // empty = show all

        function applyFilter() {
            let visible = 0;

            cards.forEach(function (card) {
                const cardTags = card.dataset.tagIds
                    ? card.dataset.tagIds.split(',').filter(Boolean)
                    : [];

                const show = activeTagIds.size === 0
                    || [...activeTagIds].every(id => cardTags.includes(id));

                card.style.display = show ? '' : 'none';
                if (show) visible++;
            });

            // "All" pill: active only when nothing selected
            const allPill = tagFilterBar.querySelector('[data-tag-id="all"]');
            if (allPill) allPill.classList.toggle('active', activeTagIds.size === 0);

            // count label
            if (filterCount) {
                if (activeTagIds.size === 0) {
                    filterCount.textContent = '';
                } else {
                    const total = cards.length;
                    filterCount.textContent =
                        'Showing ' + visible + ' of ' + total + ' recipe' + (total !== 1 ? 's' : '');
                }
            }

            // no-results state
            if (noResults) noResults.classList.toggle('d-none', visible > 0);
        }

        tagFilterBar.addEventListener('click', function (e) {
            const pill = e.target.closest('.tag-filter-pill');
            if (!pill) return;

            const tagId = pill.dataset.tagId;

            if (tagId === 'all') {
                // Reset: deselect everything
                activeTagIds.clear();
                tagFilterBar.querySelectorAll('.tag-filter-pill').forEach(p => p.classList.remove('active'));
                pill.classList.add('active');
            } else {
                // Toggle this tag
                if (activeTagIds.has(tagId)) {
                    activeTagIds.delete(tagId);
                    pill.classList.remove('active');
                } else {
                    activeTagIds.add(tagId);
                    pill.classList.add('active');
                }
            }

            applyFilter();
        });
    }

    // ── Import from URL ──────────────────────────────────────────
    const importBtn    = document.getElementById('importBtn');
    const importUrlEl  = document.getElementById('importUrl');
    const importStatus = document.getElementById('importStatus');

    if (importBtn && importUrlEl) {
        importBtn.addEventListener('click', async function () {
            const url = importUrlEl.value.trim();
            if (!url) {
                importStatus.innerHTML = '<div class="alert alert-warning py-2 small mb-0">Please enter a URL first.</div>';
                return;
            }

            importBtn.disabled = true;
            importBtn.innerHTML = '<span class="spinner-border spinner-border-sm me-1" role="status" aria-hidden="true"></span> Importing…';
            importStatus.innerHTML = '';

            try {
                const response = await fetch('/Recipe/ImportFromUrl', {
                    method:  'POST',
                    headers: { 'Content-Type': 'application/json' },
                    body:    JSON.stringify({ url })
                });

                if (!response.ok) {
                    const err = await response.json().catch(() => ({ error: 'Server error' }));
                    importStatus.innerHTML = '<div class="alert alert-danger py-2 small mb-0">'
                        + escapeHtml(err.error ?? 'Import failed.') + '</div>';
                    return;
                }

                const data = await response.json();

                if (data.error) {
                    importStatus.innerHTML = '<div class="alert alert-danger py-2 small mb-0">'
                        + escapeHtml(data.error) + '</div>';
                    return;
                }

                fillImportedRecipe(data);

                let extra = '';
                if (data.suggestedTags && data.suggestedTags.length > 0) {
                    extra = '<br><span class="text-muted">Suggested tags: <em>'
                        + data.suggestedTags.map(escapeHtml).join(', ') + '</em>'
                        + ' — add missing ones on the <a href="/Tag" target="_blank">Tags</a> page.</span>';
                }

                importStatus.innerHTML =
                    '<div class="alert alert-success py-2 small mb-0">'
                    + '<i class="bi bi-check-circle me-1"></i>'
                    + '<strong>Imported!</strong> Review and adjust the fields below before saving.'
                    + extra + '</div>';

            } catch (e) {
                importStatus.innerHTML = '<div class="alert alert-danger py-2 small mb-0">'
                    + 'Import failed: ' + escapeHtml(e.message) + '</div>';
            } finally {
                importBtn.disabled = false;
                importBtn.innerHTML = '<i class="bi bi-cloud-download me-1"></i> Import';
            }
        });

        importUrlEl.addEventListener('keydown', function (e) {
            if (e.key === 'Enter') { e.preventDefault(); importBtn.click(); }
        });
    }
});
