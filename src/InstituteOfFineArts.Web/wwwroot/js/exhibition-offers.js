// Offers to the exhibition pool (BR-55)
// The price is only asked for a painting for sale
document.querySelectorAll('[data-offer-form]').forEach(function (form) {
    var choice = form.querySelector('[data-offer-choice]');
    var price = form.querySelector('[data-offer-price]');
    var input = price.querySelector('input');
    function update() {
        price.hidden = choice.value !== 'SALE';
        input.required = !price.hidden;
        input.disabled = price.hidden;
    }
    choice.addEventListener('change', update);
    update();
});
