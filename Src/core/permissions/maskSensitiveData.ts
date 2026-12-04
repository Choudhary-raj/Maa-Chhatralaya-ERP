/** Masks phone numbers when Super Admin privacy is set to MASKED. */
export function maskPhone(phone: string, shouldMask: boolean): string {
  if (!shouldMask) return phone;
  const digits = phone.replace(/\D/g, '');
  if (digits.length < 4) return '******';
  return `******${digits.slice(-4)}`;
}

/** Masks monetary values when Super Admin privacy is set to MASKED. */
export function maskCurrency(amount: number, shouldMask: boolean): string {
  if (!shouldMask) {
    return `₹${amount.toLocaleString('en-IN')}`;
  }
  return '₹••,•••';
}

/** Masks personal names partially in privacy-masked support views. */
export function maskName(name: string, shouldMask: boolean): string {
  if (!shouldMask) return name;
  return name
    .split(' ')
    .map((part) => (part.length <= 2 ? `${part[0] ?? ''}*` : `${part.slice(0, 2)}***`))
    .join(' ');
}
