import { AbstractControl, ValidationErrors } from '@angular/forms';

/**
 * Optional phone validator: an empty value passes, otherwise the value must look
 * like a phone number — an optional leading '+', then 7–15 digits, allowing
 * spaces, dashes and parentheses as separators. Returns `{ phone: true }` when invalid.
 */
export function phoneValidator(control: AbstractControl): ValidationErrors | null {
  const value = (control.value ?? '').toString().trim();
  if (!value) {
    return null;
  }

  const digits = value.replace(/\D/g, '');
  const hasPhoneShape = /^\+?[\d\s\-()]+$/.test(value);
  if (!hasPhoneShape || digits.length < 7 || digits.length > 15) {
    return { phone: true };
  }

  return null;
}
