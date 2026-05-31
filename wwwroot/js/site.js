window.formatDoctorAppPhone = function (value) {
    let digits = (value || '').replace(/\D/g, '');

    if (digits.startsWith('380')) {
        digits = digits.slice(0, 12);
    } else if (digits.startsWith('0')) {
        digits = `38${digits.slice(0, 10)}`;
    } else if (digits.startsWith('80')) {
        digits = `3${digits.slice(0, 11)}`;
    } else if (digits.length > 0) {
        digits = `380${digits.slice(0, 9)}`;
    }

    const operator = digits.slice(3, 5);
    const first = digits.slice(5, 8);
    const second = digits.slice(8, 10);
    const third = digits.slice(10, 12);

    let formatted = '+380';
    if (operator) {
        formatted += ` (${operator}`;
    }
    if (operator.length === 2) {
        formatted += ')';
    }
    if (first) {
        formatted += ` ${first}`;
    }
    if (second) {
        formatted += `-${second}`;
    }
    if (third) {
        formatted += `-${third}`;
    }

    return formatted;
};

document.addEventListener('DOMContentLoaded', () => {
    document.querySelectorAll('.js-phone-input').forEach(input => {
        input.addEventListener('input', () => {
            input.value = window.formatDoctorAppPhone(input.value);
        });

        input.addEventListener('blur', () => {
            input.value = window.formatDoctorAppPhone(input.value);
        });

        if (input.value) {
            input.value = window.formatDoctorAppPhone(input.value);
        }
    });

    document.querySelectorAll('.js-email-input').forEach(input => {
        input.addEventListener('blur', () => {
            input.value = input.value.trim().toLowerCase();
        });
    });
});
