import sys, zlib
import numpy as np
import pandas as pd

OUT = sys.argv[1] if len(sys.argv) > 1 else "."
rng = np.random.default_rng(42)

SECURITIES = [
    ("NOVA", "Novatech Inc.",     "Technology",       120.0, 0.20, 0.32, 1.30),
    ("STBL", "Stablecore Corp.",  "Consumer Staples",  65.0, 0.07, 0.14, 0.50),
    ("GRNE", "Greenfield Energy", "Energy",            45.0, 0.09, 0.28, 0.85),
    ("MEDX", "MedixCare",         "Healthcare",        88.0, 0.12, 0.18, 0.60),
    ("FINC", "Fintrust Bancorp",  "Financials",        52.0, 0.10, 0.26, 1.10),
]
N_DAYS = 504
market_returns = np.random.default_rng(7).normal(0.0004, 0.011, N_DAYS)
dates = pd.bdate_range("2023-01-02", periods=N_DAYS)

rows = []
for ticker, company, sector, start_price, drift, vol, beta in SECURITIES:
    # zlib.crc32 is stable across runs (unlike hash() on str, which is
    # randomized per interpreter process) -- keeps the data reproducible.
    r = np.random.default_rng(zlib.crc32(ticker.encode()))
    dd = drift / 252
    dv = vol / np.sqrt(252)
    mc = beta * market_returns
    idio = np.sqrt(max(dv**2 - np.var(mc), (dv * 0.3)**2))
    rets = dd + mc + r.normal(0, idio, N_DAYS)
    close = start_price * np.exp(np.cumsum(rets))
    open_ = np.roll(close, 1); open_[0] = start_price
    iv = dv * 0.5
    high = np.maximum(open_, close) * (1 + np.abs(r.normal(0, iv, N_DAYS)))
    low = np.minimum(open_, close) * (1 - np.abs(r.normal(0, iv, N_DAYS)))
    vols = r.integers(200_000, 2_000_000, N_DAYS)
    for i, d in enumerate(dates):
        rows.append(dict(ticker=ticker, date=d.strftime("%Y-%m-%d"), open=round(open_[i], 2),
                         high=round(high[i], 2), low=round(low[i], 2), close=round(close[i], 2), volume=int(vols[i])))

price_df = pd.DataFrame(rows)
price_df.to_csv(f"{OUT}/prices.csv", index=False)
pd.DataFrame([(s[0], s[1], s[2]) for s in SECURITIES], columns=["ticker", "company", "sector"]).to_csv(f"{OUT}/securities.csv", index=False)

pivot = price_df.pivot(index="date", columns="ticker", values="close"); pivot.index = pd.to_datetime(pivot.index)
tickers = [s[0] for s in SECURITIES]
held = {t: 0 for t in tickers}
txns = []
for t in tickers:
    d = dates[rng.integers(3, 15)]; q = int(rng.integers(50, 200))
    txns.append(dict(ticker=t, date=d.strftime("%Y-%m-%d"), type="Buy", quantity=q, price=round(pivot.loc[d, t], 2)))
    held[t] += q
for _ in range(18):
    t = rng.choice(tickers); d = dates[int(rng.integers(20, N_DAYS - 5))]
    typ = rng.choice(["Buy", "Sell"], p=[0.7, 0.3]) if held[t] > 20 else "Buy"
    if typ == "Sell":
        q = int(rng.integers(10, max(11, held[t] // 2))); held[t] -= q
    else:
        q = int(rng.integers(10, 80)); held[t] += q
    txns.append(dict(ticker=t, date=d.strftime("%Y-%m-%d"), type=typ, quantity=q, price=round(pivot.loc[d, t], 2)))

tdf = pd.DataFrame(txns).sort_values(["date"], kind="stable").reset_index(drop=True)
tdf.insert(0, "id", range(1, len(tdf) + 1))
tdf.to_csv(f"{OUT}/transactions.csv", index=False)
print("prices", price_df.shape, "transactions", tdf.shape, "sells", int((tdf.type == "Sell").sum()))
