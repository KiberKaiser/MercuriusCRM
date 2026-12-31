export async function fetchNbuRate(currency: 'EUR' | 'USD'): Promise<number> {
  const res = await fetch(`https://bank.gov.ua/NBUStatService/v1/statdirectory/exchange?valcode=${currency}&json`);
  const data = await res.json();
  return data?.[0]?.rate ?? 0;
}
