// Client-side validation settings (jQuery Validation)
// Rich text fields hide their textarea behind the editor: check them too, and go to the editor when one is the first error
jQuery.validator.setDefaults({ ignore: ":hidden:not(textarea[data-rich-text])" });
jQuery(document).on("invalid-form.validate", "form", function (e, validator) {
    var first = validator.errorList[0] && validator.errorList[0].element;
    if (!first || !first.matches("textarea[data-rich-text]")) { return; }
    var editor = window.tinymce && tinymce.get(first.id);
    if (editor) {
        editor.getContainer().scrollIntoView({ block: "center" });
        editor.focus();
    }
});
