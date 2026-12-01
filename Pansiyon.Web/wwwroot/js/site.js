document.querySelectorAll('form[data-confirm]').forEach(form => {
    form.addEventListener('submit', event => { if (!window.confirm(form.dataset.confirm)) event.preventDefault(); });
});
const checkIn = document.querySelector('[data-checkin]');
const checkOut = document.querySelector('[data-checkout]');
const rate = document.querySelector('[data-rate]');
const estimate = document.querySelector('[data-estimate]');
function calculate() {
    if (!checkIn || !checkOut || !rate || !estimate) return;
    const nights = (Date.parse(checkOut.value) - Date.parse(checkIn.value)) / 86400000;
    const amount = Number(rate.value.replace(/\./g, '').replace(',', '.'));
    estimate.textContent = Number.isInteger(nights) && nights > 0 && amount > 0
        ? `${nights} gece · ${new Intl.NumberFormat('tr-TR', { style: 'currency', currency: 'TRY' }).format(nights * amount)}`
        : 'Geçerli bir tarih aralığı ve ücret girin';
}
[checkIn, checkOut, rate].forEach(input => input?.addEventListener('input', calculate));
calculate();
