(() => {
  // Auto-submit date selector on change so switching dates takes one click.
  document.querySelectorAll('[data-auto-submit="date"]').forEach((input) => {
    input.addEventListener("change", () => {
      if (input.value && input.form) {
        input.form.submit();
      }
    });
  });

  // Dismissible feedback alerts without relying on Bootstrap JS styling.
  document.querySelectorAll("[data-dismiss-alert]").forEach((btn) => {
    btn.addEventListener("click", () => {
      const alert = btn.closest(".dt-alert");
      if (alert) {
        alert.remove();
      }
    });
  });

  // Dashboard meal-type filter pills.
  const filterButtons = Array.from(document.querySelectorAll("[data-meal-filter]"));
  const mealGroups = Array.from(document.querySelectorAll("[data-meal-group]"));
  const emptyFilterMsg = document.querySelector("[data-filter-empty]");

  if (filterButtons.length > 0 && mealGroups.length > 0) {
    filterButtons.forEach((btn) => {
      btn.addEventListener("click", () => {
        const selected = btn.getAttribute("data-meal-filter") || "all";

        filterButtons.forEach((other) => {
          const active = other === btn;
          other.classList.toggle("is-active", active);
          other.setAttribute("aria-pressed", String(active));
        });

        let visibleCount = 0;
        mealGroups.forEach((group) => {
          const groupType = group.getAttribute("data-meal-group");
          const show = selected === "all" || groupType === selected;
          group.classList.toggle("is-hidden", !show);
          if (show) {
            visibleCount++;
          }
        });

        if (emptyFilterMsg) {
          emptyFilterMsg.classList.toggle("is-visible", visibleCount === 0);
        }
      });
    });
  }

  // Live calorie & macro preview on Create/Edit Meal form.
  const preview = document.querySelector("[data-meal-preview]");
  if (preview) {
    const nameInput = document.getElementById("Name");
    const typeSelect = document.getElementById("MealType");
    const dateInput = document.getElementById("Date");
    const caloriesInput = document.getElementById("Calories");
    const proteinInput = document.getElementById("ProteinGrams");
    const carbsInput = document.getElementById("CarbsGrams");
    const fatInput = document.getElementById("FatGrams");
    const estimateBtn = document.querySelector("[data-apply-macro-estimate]");

    const previewName = preview.querySelector("[data-preview-name]");
    const previewMeta = preview.querySelector("[data-preview-meta]");
    const previewCalories = preview.querySelector("[data-preview-calories]");
    const previewProtein = preview.querySelector("[data-preview-protein]");
    const previewCarbs = preview.querySelector("[data-preview-carbs]");
    const previewFat = preview.querySelector("[data-preview-fat]");
    const previewProteinKcal = preview.querySelector("[data-preview-protein-kcal]");
    const previewCarbsKcal = preview.querySelector("[data-preview-carbs-kcal]");
    const previewFatKcal = preview.querySelector("[data-preview-fat-kcal]");
    const previewEstimate = preview.querySelector("[data-preview-estimate]");
    const segP = preview.querySelector("[data-seg-protein]");
    const segC = preview.querySelector("[data-seg-carbs]");
    const segF = preview.querySelector("[data-seg-fat]");

    const parseNum = (el) => {
      if (!el) return 0;
      const val = parseFloat(el.value);
      return Number.isFinite(val) && val > 0 ? val : 0;
    };

    const formatNum = (val) =>
      Number.isInteger(val) ? val.toLocaleString() : val.toFixed(1).replace(/\.0$/, "");

    const updatePreview = () => {
      const name = nameInput?.value?.trim();
      const mealTypeText = typeSelect?.options?.[typeSelect.selectedIndex]?.text || "Meal";
      const dateVal = dateInput?.value || "";

      if (previewName) {
        previewName.textContent = name || "Untitled meal";
      }
      if (previewMeta) {
        previewMeta.textContent = dateVal ? `${mealTypeText} · ${dateVal}` : mealTypeText;
      }

      const cal = Math.round(parseNum(caloriesInput));
      const p = parseNum(proteinInput);
      const c = parseNum(carbsInput);
      const f = parseNum(fatInput);

      const pKcal = Math.round(p * 4);
      const cKcal = Math.round(c * 4);
      const fKcal = Math.round(f * 9);
      const totalMacroKcal = pKcal + cKcal + fKcal;

      if (previewCalories) previewCalories.textContent = cal.toLocaleString();
      if (previewProtein) previewProtein.textContent = `${formatNum(p)} g`;
      if (previewCarbs) previewCarbs.textContent = `${formatNum(c)} g`;
      if (previewFat) previewFat.textContent = `${formatNum(f)} g`;
      if (previewProteinKcal) previewProteinKcal.textContent = `${pKcal.toLocaleString()} kcal`;
      if (previewCarbsKcal) previewCarbsKcal.textContent = `${cKcal.toLocaleString()} kcal`;
      if (previewFatKcal) previewFatKcal.textContent = `${fKcal.toLocaleString()} kcal`;
      if (previewEstimate) previewEstimate.textContent = `${totalMacroKcal.toLocaleString()} kcal`;

      if (totalMacroKcal > 0) {
        const pPct = (pKcal / totalMacroKcal) * 100;
        const cPct = (cKcal / totalMacroKcal) * 100;
        const fPct = Math.max(0, 100 - pPct - cPct);
        if (segP) segP.style.width = `${pPct.toFixed(1)}%`;
        if (segC) segC.style.width = `${cPct.toFixed(1)}%`;
        if (segF) segF.style.width = `${fPct.toFixed(1)}%`;
      } else {
        if (segP) segP.style.width = "0%";
        if (segC) segC.style.width = "0%";
        if (segF) segF.style.width = "0%";
      }

      if (estimateBtn) {
        estimateBtn.disabled = totalMacroKcal <= 0 || totalMacroKcal > 10000;
      }
    };

    [nameInput, typeSelect, dateInput, caloriesInput, proteinInput, carbsInput, fatInput].forEach((el) => {
      if (el) {
        el.addEventListener("input", updatePreview);
        el.addEventListener("change", updatePreview);
      }
    });

    if (estimateBtn && caloriesInput) {
      estimateBtn.addEventListener("click", () => {
        const est = Math.round(parseNum(proteinInput) * 4 + parseNum(carbsInput) * 4 + parseNum(fatInput) * 9);
        if (est >= 0 && est <= 10000) {
          caloriesInput.value = String(est);
          caloriesInput.dispatchEvent(new Event("input", { bubbles: true }));
          caloriesInput.focus();
        }
      });
    }

    updatePreview();
  }
})();
