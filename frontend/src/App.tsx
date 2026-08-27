import { useState } from 'react';
import './App.css';

function App() {
  const [originalUrl, setOriginalUrl] = useState('');
  const [shortUrl, setShortUrl] = useState('');
  const [error, setError] = useState('');
  const [copied, setCopied] = useState(false);

  const generateShortUrl = async () => {
    const trimmedUrl = originalUrl.trim();
    if (!trimmedUrl) {
      setError('Please enter a valid URL.');
      setShortUrl('');
      return;
    }

    try {
      new URL(trimmedUrl);
    } catch {
      setError('The URL is not valid. Use the format https://example.com');
      setShortUrl('');
      return;
    }

    setError('');
    setCopied(false);

    try {
      const response = await fetch(`/api/shorten?url=${encodeURIComponent(trimmedUrl)}`, {
        method: 'POST',
      });

      if (!response.ok) {
        throw new Error(`Server returned ${response.status}`);
      }

      const data = await response.json();
      const hash = typeof data.shortUrl === 'string' ? data.shortUrl : data.url;

      if (!hash) {
        throw new Error('Invalid response from API');
      }

      const target = import.meta.env.VITE_SERVER_HTTPS || import.meta.env.VITE_SERVER_HTTP;
      const generatedUrl = `${target}/${hash}`;

      setShortUrl(generatedUrl);
    } catch (err) {
      console.error('Error generating short URL:', err);
      setError('Unable to generate short URL. Check the API endpoint and try again.');
      setShortUrl('');
    }
  };

  const copyShortUrl = async () => {
    if (!shortUrl) {
      return;
    }

    try {
      await navigator.clipboard.writeText(shortUrl);
      setCopied(true);
    } catch (err) {
      console.error('Error copying to clipboard:', err);
      setCopied(false);
    }
  };

  return (
    <div className="app-container">
      <header className="app-header">
        <h1 className="app-title">URL Shortener</h1>
        <p className="app-subtitle">Enter a URL, generate a short version, and copy it with one click.</p>
      </header>

      <main className="main-content">
        <section className="shortener-section" aria-labelledby="shortener-heading">
          <div className="card">
            <div className="section-header">
              <div>
                <h2 id="shortener-heading" className="section-title">Generate your short URL</h2>
                <p className="section-description">Enter the web address you want to shorten and click the button.</p>
              </div>
            </div>

            <div className="shortener-form">
              <label htmlFor="original-url" className="input-label">
                Original URL
              </label>
              <div className="input-row">
                <input
                  id="original-url"
                  type="url"
                  value={originalUrl}
                  onChange={(e) => {
                    setOriginalUrl(e.target.value);
                    setError('');
                    setCopied(false);
                  }}
                  placeholder="https://example.com"
                  className="url-input"
                />
                <button type="button" className="primary-button" onClick={generateShortUrl}>
                  Generate short URL
                </button>
              </div>

              {error && (
                <div className="error-message" role="alert" aria-live="polite">
                  {error}
                </div>
              )}

              <div className="short-url-panel">
                <span className="short-url-label">Generated short URL</span>
                <div className="short-url-output" aria-live="polite">
                  {shortUrl || 'The short URL will appear here after generation.'}
                </div>
                <button
                  type="button"
                  className="copy-button"
                  onClick={copyShortUrl}
                  disabled={!shortUrl}
                  aria-disabled={!shortUrl}
                >
                  {copied ? 'Copied' : 'Copy URL'}
                </button>
              </div>
            </div>
          </div>
        </section>
      </main>

      <footer className="app-footer">
        <p>Simple and fast for generating short URLs.</p>
      </footer>
    </div>
  );
}

export default App;
