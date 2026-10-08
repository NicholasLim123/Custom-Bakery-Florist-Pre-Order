document.querySelectorAll('img[data-fallback]').forEach(image => {
    const fallback = () => {
        if (!image.dataset.fallback) return;
        const source = image.dataset.fallback;
        delete image.dataset.fallback;
        image.src = source;
    };
    image.addEventListener('error', fallback, { once: true });
    if (image.complete && image.naturalWidth === 0) fallback();
});
document.querySelectorAll('form[data-confirm]').forEach(form => form.addEventListener('submit', event => {
    if (!confirm(form.dataset.confirm)) event.preventDefault();
}));
document.querySelectorAll('button[data-delete-confirm]').forEach(button => button.addEventListener('click', event => {
    if (!confirm(button.dataset.deleteConfirm)) event.preventDefault();
}));
const customize = document.getElementById('customize-form');
if (customize) {
    const quantity = document.getElementById('quantity');
    const updatePrice = () => {
        const extras = [...customize.querySelectorAll('input[data-price]:checked')].reduce((sum, input) => sum + Number(input.dataset.price), 0);
        const count = Math.max(1, Number(quantity.value) || 1);
        document.getElementById('live-price').textContent = 'RM ' + ((Number(customize.dataset.base) + extras) * count).toFixed(2);
        customize.querySelectorAll('fieldset').forEach(group => {
            const chosen = group.querySelectorAll('input:checked').length;
            group.querySelectorAll('input[type="checkbox"]').forEach(input => input.disabled = !input.checked && chosen >= Number(group.dataset.max));
        });
    };
    customize.addEventListener('change', updatePrice);
    quantity.addEventListener('input', updatePrice);
    customize.addEventListener('submit', event => {
        customize.querySelectorAll('fieldset').forEach(group => {
            const chosen = group.querySelectorAll('input:checked').length;
            if (chosen < Number(group.dataset.min) || chosen > Number(group.dataset.max)) {
                event.preventDefault();
                alert('Please check your selections for ' + group.querySelector('legend').textContent + '.');
            }
        });
        customize.querySelectorAll('input[type="radio"]:checked').forEach(input => {
            const hidden = document.createElement('input');
            hidden.type = 'hidden'; hidden.name = 'OptionIDs'; hidden.value = input.value; customize.appendChild(hidden);
        });
    });
    updatePrice();
}
const deliveryDate = document.getElementById('delivery-date');
if (deliveryDate) {
    let request = 0;
    deliveryDate.addEventListener('change', async () => {
        const revision = ++request;
        const select = document.getElementById('delivery-slot');
        const help = document.getElementById('slot-help');
        select.disabled = true;
        help.textContent = 'Checking available places…';
        try {
            const response = await fetch('/Shop/Availability?date=' + encodeURIComponent(deliveryDate.value));
            if (!response.ok) throw new Error();
            const slots = await response.json();
            if (revision !== request) return;
            select.replaceChildren(new Option('Choose a time slot', ''));
            slots.forEach(slot => {
                const remaining = Math.max(0, slot.capacity - slot.ordersTaken);
                const option = new Option(slot.name + ' · ' + slot.startTime.slice(0,5) + '–' + slot.endTime.slice(0,5) + ' · ' + remaining + ' places left', slot.timeSlotID);
                option.disabled = remaining === 0;
                select.add(option);
            });
            help.textContent = 'Availability is checked again when you place your order.';
            select.disabled = false;
        } catch {
            if (revision === request) help.textContent = 'Could not check availability. Please change the date to try again.';
        }
    });
}
