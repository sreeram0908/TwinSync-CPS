
FROM python:3.12-slim

WORKDIR /app

RUN pip install --no-cache-dir numpy flask

COPY main.py .
COPY templates ./templates

EXPOSE 5000 5001

CMD ["python", "-u", "main.py"]
