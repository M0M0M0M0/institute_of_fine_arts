// Exhibition proposal: display only or for sale (BR-55)
// No price for a painting that is only shown
(function () {
    var box = document.getElementById('NotForSale');
    var price = document.getElementById('AskingPrice');
    if (!box || !price) { return; }
    function update() { price.disabled = box.checked; }
    box.addEventListener('change', update);
    update();
})();
