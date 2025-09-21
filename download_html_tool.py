"""
HTML Download Tool for Playwright MCP
Provides functionality to download or retrieve HTML content from the current page
"""

import os
import json
from datetime import datetime
from typing import Optional, Dict, Any


class HtmlDownloader:
    """Tool for downloading or retrieving HTML content from web pages"""

    def __init__(self):
        self.last_error = None
        self.last_download = None

    def download_html(self, page_html: str, filename: Optional[str] = None) -> Dict[str, Any]:
        """
        Downloads or returns the HTML content of the current page

        Args:
            page_html: HTML content from the page
            filename: Optional filename to save HTML to

        Returns:
            Dictionary with operation result
        """
        try:
            # Validate HTML content
            if not page_html:
                raise ValueError("No HTML content provided")

            if len(page_html) < 10:  # Basic sanity check
                raise ValueError("HTML content appears to be invalid or too short")

            # If filename is provided, save to file
            if filename:
                return self._save_to_file(page_html, filename)
            else:
                return self._return_html(page_html)

        except Exception as e:
            self.last_error = str(e)
            return {
                'success': False,
                'error': str(e),
                'error_type': type(e).__name__,
                'timestamp': datetime.now().isoformat()
            }

    def _save_to_file(self, html_content: str, filename: str) -> Dict[str, Any]:
        """Save HTML content to a file with proper error handling"""

        try:
            # Validate filename
            if not filename or not isinstance(filename, str):
                raise ValueError("Invalid filename provided")

            # Clean and prepare filename
            filename = filename.strip()
            if not filename:
                raise ValueError("Filename cannot be empty")

            # Add .html extension if not present
            if not filename.endswith('.html'):
                filename += '.html'

            # Sanitize filename (remove invalid characters)
            invalid_chars = '<>:"|?*'
            for char in invalid_chars:
                filename = filename.replace(char, '_')

            # Create directory if needed
            directory = os.path.dirname(filename)
            if directory and not os.path.exists(directory):
                os.makedirs(directory, exist_ok=True)

            # Write file with UTF-8 encoding
            with open(filename, 'w', encoding='utf-8') as f:
                f.write(html_content)

            # Get file stats
            file_stats = os.stat(filename)

            self.last_download = {
                'filename': filename,
                'timestamp': datetime.now().isoformat()
            }

            return {
                'success': True,
                'message': f'HTML successfully saved to {filename}',
                'filename': os.path.abspath(filename),
                'size_bytes': file_stats.st_size,
                'size_readable': self._format_file_size(file_stats.st_size),
                'timestamp': datetime.now().isoformat()
            }

        except PermissionError:
            raise PermissionError(f"Permission denied: Cannot write to {filename}")
        except IOError as e:
            raise IOError(f"IO Error while saving file: {str(e)}")
        except Exception as e:
            raise Exception(f"Unexpected error while saving file: {str(e)}")

    def _return_html(self, html_content: str) -> Dict[str, Any]:
        """Return HTML content with metadata"""

        # Extract title if possible
        title = "Unknown"
        try:
            import re
            title_match = re.search(r'<title>(.*?)</title>', html_content, re.IGNORECASE)
            if title_match:
                title = title_match.group(1)
        except:
            pass

        return {
            'success': True,
            'html': html_content,
            'size_bytes': len(html_content),
            'size_readable': self._format_file_size(len(html_content)),
            'title': title,
            'timestamp': datetime.now().isoformat()
        }

    def _format_file_size(self, size_bytes: int) -> str:
        """Format file size in human-readable format"""
        for unit in ['B', 'KB', 'MB', 'GB']:
            if size_bytes < 1024.0:
                return f"{size_bytes:.2f} {unit}"
            size_bytes /= 1024.0
        return f"{size_bytes:.2f} TB"

    def get_last_error(self) -> Optional[str]:
        """Get the last error that occurred"""
        return self.last_error

    def get_last_download(self) -> Optional[Dict[str, Any]]:
        """Get information about the last successful download"""
        return self.last_download


# JavaScript function to inject into the page
JS_DOWNLOAD_FUNCTION = """
async function downloadHtml(filename = null) {
    try {
        const htmlContent = document.documentElement.outerHTML;

        if (!htmlContent || htmlContent.length === 0) {
            throw new Error('Failed to retrieve HTML content');
        }

        if (filename) {
            // Browser-side download
            const blob = new Blob([htmlContent], { type: 'text/html' });
            const url = window.URL.createObjectURL(blob);
            const a = document.createElement('a');
            a.href = url;
            a.download = filename.endsWith('.html') ? filename : filename + '.html';
            document.body.appendChild(a);
            a.click();
            document.body.removeChild(a);
            window.URL.revokeObjectURL(url);

            return {
                success: true,
                message: `Downloading as ${a.download}`,
                size: htmlContent.length
            };
        } else {
            return {
                success: true,
                html: htmlContent,
                size: htmlContent.length,
                title: document.title,
                url: window.location.href
            };
        }
    } catch (error) {
        return {
            success: false,
            error: error.message
        };
    }
}

// Execute the function
downloadHtml(arguments[0]);
"""


def create_download_html_tool():
    """Factory function to create a new HtmlDownloader instance"""
    return HtmlDownloader()


if __name__ == "__main__":
    # Example usage
    downloader = create_download_html_tool()

    # Test with sample HTML
    test_html = """<!DOCTYPE html>
<html>
<head>
    <title>Test Page</title>
</head>
<body>
    <h1>Test Content</h1>
    <p>This is a test page.</p>
</body>
</html>"""

    # Test returning HTML
    result = downloader.download_html(test_html)
    print("Return HTML result:", json.dumps(result, indent=2))

    # Test saving to file
    result = downloader.download_html(test_html, "test_output")
    print("\nSave to file result:", json.dumps(result, indent=2))